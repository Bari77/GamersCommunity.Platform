using System.Text.Json;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Services;
using Microsoft.Extensions.Options;
using Moq;
using Platform.Consumer.Configuration;
using Platform.Consumer.Integration;
using Platform.Consumer.Security;
using Platform.Consumer.Services.Data;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Tests.Services.Data;

/// <summary>
/// What a player reads about their own ban, and the terms asked from the accounts older than them.
/// </summary>
public sealed class BannedPlayerTests : IDisposable
{
    private readonly GamersCommunityDbContext _context = new FakeDataset().CreateFakeContext();
    private readonly User _player;

    public BannedPlayerTests()
    {
        _player = _context.Users.First(u => u.Id == 1);
        _context.Accounts.Add(new Account { Id = _player.IdKeycloak, UserName = "p@example.test", Email = "p@example.test" });
        _context.SaveChanges();
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task Banned_player_reads_the_reason_but_not_the_moderator()
    {
        Assert.Equal(JsonValueKind.Null, (await BanAsync()).ValueKind);
        AddBan("Old one", DateTime.UtcNow.AddDays(1));
        AddBan("Sells accounts", null);
        await _context.SaveChangesAsync();

        var ban = await BanAsync();

        Assert.Equal("Sells accounts", ban.GetProperty("reason").GetString());
        Assert.Equal("cheating", ban.GetProperty("rule").GetString());
        Assert.False(ban.TryGetProperty("modoNickname", out _));
        Assert.Equal("BANNED", (await Assert.ThrowsAsync<BadRequestException>(() => UsersAsync("Load", new { }))).Code);
    }

    [Fact]
    public async Task Older_account_confirms_its_age_then_the_terms_only_when_they_change()
    {
        var before = await UsersAsync("Load", new { });
        Assert.True(before.GetProperty("termsRequired").GetBoolean());
        Assert.True(before.GetProperty("ageRequired").GetBoolean());

        var refused = await Assert.ThrowsAsync<ForbiddenException>(() => UsersAsync("AcceptTerms", new { termsVersion = TermsPolicy.CurrentVersion, birthDate = DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) }));
        Assert.Equal("UNDER_AGE", refused.Code);
        var after = await UsersAsync("AcceptTerms", new { termsVersion = TermsPolicy.CurrentVersion, birthDate = "1990-01-01" });
        Assert.False(after.GetProperty("termsRequired").GetBoolean());
        Assert.False(after.GetProperty("ageRequired").GetBoolean());

        _context.Accounts.Single(a => a.Id == _player.IdKeycloak).TermsVersion = TermsPolicy.CurrentVersion - 1;
        await _context.SaveChangesAsync();
        Assert.True((await UsersAsync("Load", new { })).GetProperty("termsRequired").GetBoolean());
        await UsersAsync("AcceptTerms", new { termsVersion = TermsPolicy.CurrentVersion });
        Assert.False((await UsersAsync("Load", new { })).GetProperty("termsRequired").GetBoolean());
    }

    private void AddBan(string reason, DateTime? endDate) => _context.Banneds.Add(new Banned
    {
        PublicId = Guid.NewGuid(),
        Kind = SanctionKinds.Ban,
        Rule = "cheating",
        Entitled = reason,
        BeginDate = DateTime.UtcNow.AddMinutes(-1),
        EndDate = endDate,
        IdUserBan = _player.Id,
        IdModo = 2,
    });

    private Task<JsonElement> BanAsync() => SendAsync(
        new AccountDataService(_context, Mock.Of<IGameAccountDataReader>(), Mock.Of<IMessageContentCipher>(), TimeProvider.System), "GetBan", new { });

    private Task<JsonElement> UsersAsync(string action, object data) => SendAsync(
        new UsersService(_context, Options.Create(new AppSettings { AvatarSettings = new AvatarSettings { AvatarBaseUrl = "" } }), new NoopUserIdentityPublisher()), action, data);

    private async Task<JsonElement> SendAsync(IBusService service, string action, object data)
    {
        using var document = JsonDocument.Parse(await service.HandleAsync(new BusMessage
        {
            Type = BusServiceTypeEnum.DATA,
            Resource = service.Resource,
            Action = action,
            Data = JsonSerializer.Serialize(data),
            Caller = new CallerIdentity { Subject = _player.IdKeycloak.ToString() },
        }));
        return document.RootElement.Clone();
    }
}
