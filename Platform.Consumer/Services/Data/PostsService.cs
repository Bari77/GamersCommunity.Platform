using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Security;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Consumer.Services.Data;

/// <summary>
/// Posts are public to read. Only their author writes them, and the author is always the caller.
/// Site moderators can delete any post, but never edit one.
/// </summary>
public class PostsService(GamersCommunityDbContext context)
    : GenericDataService<GamersCommunityDbContext, Post>(context, "Posts")
{
    public override async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        return message.Action.ToUpperInvariant() switch
        {
            "CREATE" => JsonSafe.Serialize(await CreateMineAsync(message, ct)),
            "UPDATE" => JsonSafe.Serialize(await UpdateMineAsync(message, ct)),
            "DELETE" => JsonSafe.Serialize(await DeleteOneAsync(message, ct)),
            _ => await base.HandleAsync(message, ct),
        };
    }

    private async Task<int> CreateMineAsync(BusMessage message, CancellationToken ct)
    {
        var caller = await RequireWriterAsync(message, ct);
        var request = await ReadPostAsync(message, ct);
        var now = DateTime.UtcNow;
        var post = new Post { PublicId = Guid.NewGuid(), IdAuthor = caller.Id, CreationDate = now };
        Apply(request, post, now);

        return await CreateAsync(post, ct);
    }

    private async Task<bool> UpdateMineAsync(BusMessage message, CancellationToken ct)
    {
        var caller = await RequireWriterAsync(message, ct);
        var post = await ResolveMineAsync(message, caller, ct);
        Apply(await ReadPostAsync(message, ct), post, DateTime.UtcNow);

        return await UpdateAsync(post.Id, post, ct);
    }

    private async Task<bool> DeleteOneAsync(BusMessage message, CancellationToken ct)
    {
        var caller = await RequireWriterAsync(message, ct);
        var post = await ResolveAsync(message, ct);
        if (post.IdAuthor != caller.Id)
            await CallerAuth.RequireSiteRoleAsync(Context, message, SiteRoleCodes.Moderator, ct);

        return await DeleteAsync(post.Id, ct);
    }

    private async Task<User> RequireWriterAsync(BusMessage message, CancellationToken ct)
    {
        var caller = await CallerAuth.RequireUserAsync(Context, message, ct);
        await CallerAuth.EnsureNotBannedAsync(Context, caller.Id, ct);
        return caller;
    }

    private async Task<Post> ResolveMineAsync(BusMessage message, User caller, CancellationToken ct)
    {
        var post = await ResolveAsync(message, ct);
        return post.IdAuthor == caller.Id
            ? post
            : throw new ForbiddenException("FORBIDDEN", "Not the author of this post");
    }

    private async Task<Post> ReadPostAsync(BusMessage message, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var request = ConsumerParamParser.ToObject<Post>(message.Data);
        if (string.IsNullOrWhiteSpace(request.Body))
            throw new BadRequestException("BODY_MANDATORY", "Body mandatory");
        if (!await Context.PostStatuses.AnyAsync(s => s.Id == request.IdStatus, ct))
            throw new BadRequestException("INVALID_STATUS", "Post status is invalid");

        return request;
    }

    private static void Apply(Post request, Post post, DateTime now)
    {
        post.Body = request.Body;
        post.MediaUrl = request.MediaUrl;
        post.MediaKind = request.MediaKind;
        post.IdStatus = request.IdStatus;
        post.ModificationDate = now;
    }
}
