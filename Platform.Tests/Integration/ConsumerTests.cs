using System.Text;
using GamersCommunity.Core.Database.Seed;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Platform.Consumer.Security;
using Platform.Database.Context;
using Platform.Database.Seed;
using RabbitMQ.Client;

namespace Platform.Tests.Integration;

[Collection(ConsumerCollection.Name)]
public class ConsumerTests(ConsumerFixture consumer)
{
    /// <summary>
    /// Anything but a refusal the service decided itself: a missing action, a query SQL Server cannot run, a broken dependency.
    /// </summary>
    private static readonly string[] FaultCodes = ["ACTION_NOT_IMPLEMENTED", "SERVICE_NOT_FOUND", "MS_ERROR", "UNHANDLED", "DESERIALIZE_ERROR"];

    [IntegrationFact]
    public async Task Health_answers() =>
        Assert.NotEqual(default, await consumer.SendAsync("Health", "Check", type: BusServiceTypeEnum.INFRA));

    [IntegrationFact]
    public async Task Every_routed_action_is_handled()
    {
        var faults = new List<string>();
        foreach (var (type, resource, actions) in GatewayRoutes.All)
        {
            foreach (var action in actions)
            {
                try
                {
                    await consumer.SendAsync(
                        resource,
                        action,
                        new { },
                        caller: consumer.Admin,
                        publicId: Guid.NewGuid(),
                        type: Enum.Parse<BusServiceTypeEnum>(type));
                }
                catch (RpcException ex) when (!FaultCodes.Contains(ex.Code))
                {
                    // Refused by a business rule: the action exists and ran.
                }
                catch (Exception ex)
                {
                    faults.Add($"{resource}.{action}: {ex.Message}");
                }
            }
        }

        Assert.Empty(faults);
    }

    [IntegrationFact]
    public async Task Reference_data_is_stored_as_declared()
    {
        await using var scope = consumer.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<GamersCommunityDbContext>();

        foreach (var seed in ReferenceTableSeedDiscovery.Discover<GamersCommunityDbContext>(typeof(ReferenceDataSeed).Assembly))
        {
            var totals = await seed.EnsureAsync(context, NullLogger.Instance);

            Assert.False(totals.HasChanges, $"{seed.GetType().Name} changed rows on the second run.");
            Assert.True(totals.Unchanged > 0, $"{seed.GetType().Name} is empty.");
        }
    }

    [IntegrationFact]
    public async Task Seeded_administrator_holds_the_admin_role()
    {
        var session = await consumer.SendAsync("Users", "Load", new { }, consumer.Admin);

        Assert.Equal("admin", Assert.Single(session.GetProperty("siteRoles").EnumerateArray()).GetString());
    }

    [IntegrationFact]
    public async Task Account_session_lasts_until_the_logout()
    {
        var credentials = new { email = "Arwen@example.test", password = "evenstar-1", birthDate = "2000-01-01", termsVersion = TermsPolicy.CurrentVersion };
        var registered = await consumer.SendAsync("Accounts", "Register", credentials);
        var session = new { refreshToken = registered.GetProperty("refreshToken").GetString() };

        var refreshed = await consumer.SendAsync("Accounts", "Refresh", session);
        Assert.Equal(registered.GetProperty("accountId").GetGuid(), refreshed.GetProperty("accountId").GetGuid());

        await consumer.SendAsync("Accounts", "Logout", session);
        var refused = await Assert.ThrowsAsync<RpcException>(() => consumer.SendAsync("Accounts", "Refresh", session));
        Assert.Equal("SESSION_EXPIRED", refused.Code);
    }

    [IntegrationFact]
    public async Task Signup_tells_the_games_who_joined()
    {
        var broker = consumer.Broker;
        var factory = new ConnectionFactory { HostName = broker.Hostname, UserName = broker.Username, Password = broker.Password };
        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync(IntegrationExchanges.PlatformEvents, ExchangeType.Fanout, durable: true);
        var queue = (await channel.QueueDeclareAsync()).QueueName;
        await channel.QueueBindAsync(queue, IntegrationExchanges.PlatformEvents, routingKey: "");

        var user = await consumer.SignUpAsync("Eowyn");

        var deadline = DateTime.UtcNow.AddSeconds(15);
        UserIdentityChangedEvent? received = null;
        while (received?.UserPublicId != user.PublicId && DateTime.UtcNow < deadline)
        {
            if (await channel.BasicGetAsync(queue, autoAck: true) is { } message)
                received = IntegrationEventSerializer.Deserialize<UserIdentityChangedEvent>(Encoding.UTF8.GetString(message.Body.Span));
            else
                await Task.Delay(100);
        }

        Assert.Equal(user.PublicId, received?.UserPublicId);
        Assert.Equal("Eowyn", received?.Nickname);
    }

    [IntegrationFact]
    public async Task Dashboard_counts_who_opened_a_session_today()
    {
        await consumer.SignUpAsync("Faramir");

        var dashboard = await consumer.SendAsync("Stats", "Dashboard", new { }, consumer.Admin);

        var community = dashboard.GetProperty("community");
        Assert.True(community.GetProperty("activeToday").GetInt32() >= 1);
        Assert.True(community.GetProperty("users").GetInt32() >= 2);
        Assert.Equal(30, dashboard.GetProperty("days").GetArrayLength());
        Assert.True(dashboard.GetProperty("days")[29].GetProperty("signups").GetInt32() >= 1);
    }
}
