using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Services.Data;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Tests.Services.Data;

public class PostsServiceTests
{
    private const string Author = "11111111-1111-1111-1111-111111111111";
    private const string Stranger = "22222222-2222-2222-2222-222222222222";
    private static readonly Guid PostId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly DateTime Created = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly GamersCommunityDbContext _context = new FakeDataset().CreateFakeContext();

    public PostsServiceTests()
    {
        _context.PostStatuses.AddRange(new PostStatus { Id = 1, Entitled = "draft" }, new PostStatus { Id = 2, Entitled = "published" });
        _context.Posts.Add(new Post { Id = 1, PublicId = PostId, IdAuthor = 1, Body = "Original", IdStatus = 1, CreationDate = Created });
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task Post_is_signed_by_the_caller_whatever_the_payload_says()
    {
        var id = JsonSafe.Deserialize<int>(await SendAsync("Create", Stranger, new { idAuthor = 1, body = "Hello", idStatus = 2 }));

        var post = await _context.Posts.AsNoTracking().SingleAsync(p => p.Id == id);
        Assert.Equal(2, post.IdAuthor);
        Assert.Equal("Hello", post.Body);
        Assert.NotEqual(Guid.Empty, post.PublicId);
    }

    [Theory]
    [InlineData("Update")]
    [InlineData("Delete")]
    public async Task Someone_else_cannot_touch_a_post(string action)
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => SendAsync(action, Stranger, new { idAuthor = 2, body = "Hacked", idStatus = 2 }, PostId));

        Assert.Equal("Original", (await _context.Posts.AsNoTracking().SingleAsync()).Body);
    }

    [Fact]
    public async Task Author_edits_the_content_only()
    {
        await SendAsync("Update", Author, new { publicId = Guid.NewGuid(), idAuthor = 2, body = "Edited", mediaUrl = "/a.png", mediaKind = "image", idStatus = 2 }, PostId);

        var post = await _context.Posts.AsNoTracking().SingleAsync();
        Assert.Equal(
            (PostId, 1, Created, "Edited", "/a.png", "image", 2),
            (post.PublicId, post.IdAuthor, post.CreationDate, post.Body, post.MediaUrl, post.MediaKind, post.IdStatus));
    }

    [Fact]
    public async Task Author_deletes_the_post()
    {
        await SendAsync("Delete", Author, id: PostId);

        Assert.Empty(_context.Posts);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Site_staff_deletes_any_post_but_never_edits_it(int siteRole)
    {
        _context.UserSiteRoles.Add(new UserSiteRole { IdUser = 2, IdSiteRole = siteRole });
        await _context.SaveChangesAsync();

        await Assert.ThrowsAsync<ForbiddenException>(() => SendAsync("Update", Stranger, new { body = "Hacked", idStatus = 2 }, PostId));
        await SendAsync("Delete", Stranger, id: PostId);

        Assert.Empty(_context.Posts);
    }

    [Theory]
    [InlineData(null, 1, "BODY_MANDATORY")]
    [InlineData(" ", 1, "BODY_MANDATORY")]
    [InlineData("Hello", 9, "INVALID_STATUS")]
    public async Task Invalid_post_is_refused_before_the_database(string? body, int idStatus, string code)
    {
        var refusal = await Assert.ThrowsAsync<BadRequestException>(() => SendAsync("Create", Author, new { body, idStatus }));

        Assert.Equal(code, refusal.Code);
    }

    private Task<string> SendAsync(string action, string caller, object? data = null, Guid? id = null) =>
        new PostsService(_context).HandleAsync(new BusMessage
        {
            Type = BusServiceTypeEnum.DATA,
            Resource = "Posts",
            Action = action,
            PublicId = id,
            Data = data is null ? null : JsonSafe.Serialize(data),
            Caller = new CallerIdentity { Subject = caller },
        });
}
