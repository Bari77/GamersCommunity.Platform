using System.Text.Json;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Platform.Database.Context;

namespace Platform.Tests.Integration;

/// <summary>
/// Boots the consumer on a throwaway database (migrations and seeds included) and talks to it through RabbitMQ,
/// as the Gateway does.
/// </summary>
public sealed class ConsumerFixture : IAsyncLifetime
{
    private const string Queue = "platform_queue";
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(90);
    private ConsumerProcess? _process;
    private IHost? _host;
    private RabbitRpcClient? _rpc;

    public IServiceProvider Services => _host!.Services;

    /// <summary>
    /// Caller the settings turn into the site administrator at their first sign-in.
    /// </summary>
    public Guid Admin { get; } = Guid.NewGuid();

    public int AdminId { get; private set; }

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
            $"--AuthZ:BootstrapAdminKeycloakId={Admin}",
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

        var admin = await SendAsync("Users", "Load", new { idKeycloak = Admin, nickname = "Admin" }, Admin);
        AdminId = admin.GetProperty("id").GetInt32();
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
        var caller = Guid.NewGuid();
        var session = await SendAsync("Users", "Load", new { idKeycloak = caller, nickname }, caller);
        return new SignedUpUser(caller, session.GetProperty("id").GetInt32(), session.GetProperty("publicId").GetGuid());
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
