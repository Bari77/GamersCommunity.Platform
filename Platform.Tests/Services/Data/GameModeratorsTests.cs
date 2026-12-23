using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using Microsoft.Extensions.Options;
using Platform.Consumer.Configuration;
using Platform.Consumer.Models;
using Platform.Consumer.Security;
using Platform.Consumer.Services.Data;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Tests.Services.Data;

public class GameModeratorsTests
{
    private const int GameAdmin = 1;
    private const int GameModerator = 2;
    private const int GameMember = 3;

    private readonly GamersCommunityDbContext _context = new FakeDataset().CreateFakeContext();

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Site_staff_moderates_every_game(int siteRole)
    {
        _context.UserSiteRoles.Add(new UserSiteRole { IdUser = 1, IdSiteRole = siteRole });
        await _context.SaveChangesAsync();

        Assert.True(await AskAsync("gamea"));
        Assert.True(await AskAsync("gameb"));
    }

    [Theory]
    [InlineData(GameAdmin, true)]
    [InlineData(GameModerator, true)]
    [InlineData(GameMember, false)]
    public async Task Game_staff_moderates_its_own_game_only(int gameRole, bool expected)
    {
        _context.UserGameRoles.Add(new UserGameRole { IdUser = 1, IdGameRole = gameRole });
        await _context.SaveChangesAsync();

        Assert.Equal(expected, await AskAsync("gamea"));
        Assert.False(await AskAsync("gameb"));
    }

    [Fact]
    public async Task Players_and_banned_staff_moderate_nothing()
    {
        Assert.False(await AskAsync("gamea"));

        _context.UserSiteRoles.Add(new UserSiteRole { IdUser = 1, IdSiteRole = 2 });
        _context.Banneds.Add(new Banned
        {
            PublicId = Guid.NewGuid(),
            IdUserBan = 1,
            IdModo = 2,
            Kind = SanctionKinds.Ban,
            Entitled = "abuse",
            BeginDate = DateTime.UtcNow.AddHours(-1),
        });
        await _context.SaveChangesAsync();

        Assert.False(await AskAsync("gamea"));
    }

    [Fact]
    public async Task Anonymous_caller_is_refused() =>
        await Assert.ThrowsAsync<UnauthorizedException>(() => AskAsync("gamea", signedIn: false));

    private async Task<bool> AskAsync(string gameId, bool signedIn = true)
    {
        var service = new UsersService(_context, Options.Create(new AppSettings { AvatarSettings = new AvatarSettings { AvatarBaseUrl = "" } }), new NoopUserIdentityPublisher());
        var answer = await service.HandleAsync(new BusMessage
        {
            Type = BusServiceTypeEnum.DATA,
            Resource = "Users",
            Action = "IsGameModerator",
            Data = JsonSafe.Serialize(new { gameId }),
            Caller = signedIn ? new CallerIdentity { Subject = _context.Users.Single(u => u.Id == 1).IdKeycloak.ToString() } : null,
        });
        return JsonSafe.Deserialize<GameModeratorDto>(answer)!.IsModerator;
    }
}
