using GamersCommunity.Core.Events;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Hosting;
using GamersCommunity.Core.Logging;
using GamersCommunity.Core.Outbox;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Platform.Consumer.Configuration;
using Platform.Consumer.Integration;
using Platform.Consumer.Security;
using Platform.Consumer.Services;
using Platform.Consumer.Services.Infra;
using Platform.Database.Context;
using Platform.Database.Models;
using Platform.Database.Seed;
using Serilog;
using Serilog.Extensions.Logging;

namespace Platform.Consumer;

public class Program
{
    public static Task Main(string[] args) =>
        GamersCommunityConsumerHost.RunAsync<GamersCommunityDbContext, PlatformServiceConsumer>(
            args,
            consoleTitle: "Platform MicroService",
            configureLogging: (context, logging) =>
            {
                var loggerSettings = context.Configuration.GetSection("LoggerSettings").Get<LoggerSettings>() ?? new LoggerSettings();
                Logger.Initialize(loggerSettings, "Platform MS", context.HostingEnvironment, context.Configuration);
                logging.ClearProviders();
                Log.Information("Starting ...");
            },
            configureServices: (context, services) =>
            {
                services.AddOptions<AppSettings>().Bind(context.Configuration.GetSection("AppSettings")).ValidateOnStart();
                services.AddAccountIdentity();
                services.AddOptions<MessageEncryptionSettings>()
                    .Bind(context.Configuration.GetSection(MessageEncryptionSettings.SectionName))
                    .Validate(s => !string.IsNullOrWhiteSpace(s.Key), "MessageEncryption:Key is required.")
                    .Validate(s =>
                    {
                        try
                        {
                            return Convert.FromBase64String(s.Key).Length == 32;
                        }
                        catch (FormatException)
                        {
                            return false;
                        }
                    }, "MessageEncryption:Key must be a 32-byte Base64 AES-256 key.")
                    .ValidateOnStart();
                services.AddSingleton<IMessageContentCipher, AesGcmMessageContentCipher>();
                services.AddRealtimeEventPublisher();
                services.AddSingleton<IIntegrationEventPublisher, RabbitIntegrationEventPublisher>();
                services.AddSingleton<IUserIdentityPublisher, UserIdentityPublisher>();
                services.AddScoped<IGameCatalogPublisher, GameCatalogPublisher>();
                services.AddScoped<GameRegistry>();
                // Fails fast on a stopped game, so that the dashboard shows it unavailable at once.
                services.AddSingleton<IRabbitRpcClient>(sp => new RabbitRpcClient(
                    sp.GetRequiredService<IOptions<RabbitMQSettings>>(),
                    sp.GetRequiredService<Serilog.ILogger>(),
                    new RabbitRpcClientOptions { RequireActiveConsumer = true }));
                services.AddSingleton<IGameStatsReader, GameStatsReader>();
                services.AddScoped<IGameAccountDataReader, GameAccountDataReader>();
                services.AddOutbox<GamersCommunityDbContext>();
                services.AddSingleton<EmailFingerprint>();
                services.AddScoped<AccountEraser>();
                services.AddHostedService<DeletedAccountsCleaner>();
                services.TryAddSingleton(TimeProvider.System);
                services.AddGameDiscoveryResponder("platform");
                services.AddHostedService<GameAnnouncementsSubscriber>();
                services.AddHostedService<GameCatalogWorker>();
                services.AddScoped<Platform.Consumer.Notifications.NotificationPreferenceReader>();
                services.AddScoped<Platform.Consumer.Notifications.INotificationWriter, Platform.Consumer.Notifications.NotificationWriter>();
                services.AddScoped<Platform.Consumer.Notifications.GameNotificationDispatcher>();
                services.AddScoped<Platform.Consumer.Notifications.ContentRemovalNotifier>();
                services.AddHostedService<GameNotificationsSubscriber>();
                // Catalog-only services (Cities, FriendStatuses, EventsUsersStatuses) carry [BusInternal]
                // and stay off the bus — seed/FK helpers, not Gateway resources.
                services.Scan(scan => scan
                    .FromAssembliesOf(typeof(AppSettings))
                    .AddClasses(c => c.AssignableTo<IBusService>().WithoutAttribute<BusInternalAttribute>())
                    .AsImplementedInterfaces()
                    .WithScopedLifetime());
                services.AddScoped<HealthService>();
            },
            afterMigrate: async (db, sp, _) =>
            {
                // The host has no logging provider (ClearProviders): only Serilog reaches the console.
                using var loggerFactory = new SerilogLoggerFactory(Log.Logger);
                var seedLogger = loggerFactory.CreateLogger("ReferenceDataSeed");
                await ReferenceDataSeed.EnsureAsync(db, seedLogger);
                await AdminAccountSeed.EnsureAsync(
                    db,
                    sp.GetRequiredService<UserManager<Account>>(),
                    sp.GetRequiredService<IConfiguration>()[AdminAccountSeed.PasswordVariable],
                    sp.GetRequiredService<IOptions<AppSettings>>().Value.AvatarSettings.UrlOf(1),
                    seedLogger);
            });
}
