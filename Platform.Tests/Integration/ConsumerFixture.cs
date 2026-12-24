using System.Text.Json;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Platform.Consumer.Security;
using Platform.Database.Context;
using Platform.Database.Seed;

namespace Platform.Tests.Integration;

/// <summary>
/// Boots the consumer on a throwaway database (migrations and seeds included) and talks to it through RabbitMQ,
/// as the Gateway does.
/// </summary>
public sealed class ConsumerFixture : IAsyncLifetime
{
    private const string Queue = "platform_queue";
    public const string Password = "throwaway-player";

    private const string AdminPassword = "throwaway-admin";
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(90);
    private ConsumerProcess? _process;
    private IHost? _host;
    private RabbitRpcClient? _rpc;

    public IServiceProvider Services => _host!.Services;

    /// <summary>
    /// Administrator seeded from <c>ADMIN_PASSWORD</c>.
    /// </summary>
    public Guid Admin { get; private set; }

    public RabbitMQSettings Broker { get; } = new()
    {
        Hostname = Environment.GetEnvironmentVariable("RABBITMQ_TEST_HOST") ?? "",
        Username = Environment.GetEnvironmentVariable("RABBITMQ_TEST_USER") ?? "guest",
        Password = Environment.GetEnvironmentVariable("RABBITMQ_TEST_PASSWORD") ?? "guest",
        Timeout = 20,
    };

    public async Task InitializeAsync()
    {
        if (!IntegrationFactAttribute.IsEnabled)
            return;

        var server = Environment.GetEnvironmentVariable("SQL_TEST_CONNECTION")
            ?? throw new InvalidOperationException("SQL_TEST_CONNECTION is required in CI.");
        _rpc = new RabbitRpcClient(Options.Create(Broker), Serilog.Core.Logger.None);
        (_process, _host) = await ConsumerProcess.StartAsync(
            stopOnceBuilt: false,
            $"--ConnectionStrings:Database={server};Initial Catalog=Platform_Tests_{Guid.NewGuid():N}",
            $"--{AdminAccountSeed.PasswordVariable}={AdminPassword}",
            $"--RabbitMQ:Hostname={Broker.Hostname}",
            $"--RabbitMQ:Username={Broker.Username}",
            $"--RabbitMQ:Password={Broker.Password}");

        var deadline = DateTime.UtcNow + StartTimeout;
        while (!await _rpc.HasActiveConsumerAsync(Queue))
        {
            if (_process.Completion.IsCompleted || DateTime.UtcNow > deadline)
                throw new InvalidOperationException("The consumer did not start listening; see the log above.");

            await Task.Delay(250);
        }

        var admin = await SendAsync("Accounts", "Login", new { email = AdminAccountSeed.Email, password = AdminPassword });
        Admin = admin.GetProperty("accountId").GetGuid();
    }

    public async Task DisposeAsync()
    {
        if (_rpc is not null)
            await _rpc.DisposeAsync();

        if (_process is null || _host is null)
            return;

        await using (var scope = _host.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<GamersCommunityDbContext>().Database.EnsureDeletedAsync();

        _host.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
        await _process.Completion;
    }

    /// <summary>
    /// First sign-in of a new player.
    /// </summary>
    public async Task<SignedUpUser> SignUpAsync(string nickname)
    {
        var account = await SendAsync("Accounts", "Register", new
        {
            email = $"{Guid.NewGuid():N}@example.test",
            password = Password,
            birthDate = "2000-01-01",
            termsVersion = TermsPolicy.CurrentVersion,
        });
        var caller = account.GetProperty("accountId").GetGuid();
        var session = await SendAsync("Users", "Load", new { nickname }, caller);
        return new SignedUpUser(caller, session.GetProperty("id").GetInt32(), session.GetProperty("publicId").GetGuid());
    }

    /// <summary>
    /// Announces a new game, as its microservice does, and returns its row of the public list.
    /// </summary>
    public async Task<JsonElement> AnnounceGameAsync(IReadOnlyList<GameNotificationTypeManifest>? notifications = null)
    {
        var slug = $"game-{Guid.NewGuid():N}";
        var announced = new GameAnnouncedEvent
        {
            Game = new GameManifest
            {
                Slug = slug,
                Title = "Announced game",
                Genre = $"Genre {slug}",
                Front = new GameFrontManifest { Url = "https://game.example", Remote = "game", Export = "routes", Logo = "logo.png" },
                Resources = [new GameResourceManifest { Name = "Health", Public = ["Check"] }],
                Notifications = notifications ?? [],
            },
        };
        await using var publisher = new RabbitIntegrationEventPublisher(Options.Create(Broker), Serilog.Core.Logger.None);

        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < deadline)
        {
            await publisher.PublishAsync(IntegrationExchanges.GameAnnouncements, announced);
            await Task.Delay(200);
            foreach (var game in (await SendAsync("Games", "List")).EnumerateArray())
            {
                if (game.GetProperty("urlValue").GetString() == $"/{slug}")
                    return game;
            }
        }

        throw new TimeoutException("The announced game was never registered.");
    }

    /// <summary>
    /// Sends one bus message and returns the parsed answer.
    /// </summary>
    public async Task<JsonElement> SendAsync(
        string resource,
        string action,
        object? data = null,
        Guid? caller = null,
        Guid? publicId = null,
        int? id = null,
        BusServiceTypeEnum type = BusServiceTypeEnum.DATA)
    {
        var answer = await _rpc!.CallAsync(Queue, JsonSafe.Serialize(new BusMessage
        {
            Type = type,
            Resource = resource,
            Action = action,
            Data = data is null ? null : JsonSerializer.Serialize(data, JsonSerializerOptions.Web),
            PublicId = publicId,
            Id = id,
            Caller = caller is null ? null : new CallerIdentity { Subject = caller.ToString() },
        }));

        using var document = JsonDocument.Parse(answer);
        return document.RootElement.Clone();
    }
}
