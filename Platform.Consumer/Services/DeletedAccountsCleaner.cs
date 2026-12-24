using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Database.Context;
using Serilog;

namespace Platform.Consumer.Services;

/// <summary>
/// Once a day, removes what was only kept for a time after an account was deleted: its sanctions and reports after a
/// year, and the fingerprint of a banned address once the ban is over. Also erases who the visitor behind a report was,
/// a year after the decision.
/// </summary>
public sealed class DeletedAccountsCleaner(IServiceScopeFactory scopeFactory, TimeProvider clock, ILogger logger) : BackgroundService
{
    private const int RetentionMonths = 12;
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    public static async Task CleanAsync(GamersCommunityDbContext context, DateTime now, CancellationToken ct)
    {
        var limit = now.AddMonths(-RetentionMonths);

        context.Banneds.RemoveRange(await context.Banneds.Where(b => b.IdUserBanNavigation.DeletedAt < limit).ToListAsync(ct));
        context.Reports.RemoveRange(await context.Reports
            .Where(r => r.IdReporterNavigation!.DeletedAt < limit || r.IdTargetNavigation!.DeletedAt < limit)
            .ToListAsync(ct));
        context.BannedEmails.RemoveRange(await context.BannedEmails.Where(b => b.EndDate < now).ToListAsync(ct));
        foreach (var report in await context.Reports
            .Where(r => r.DecisionDate < limit && (r.VisitorName != null || r.VisitorEmail != null))
            .ToListAsync(ct))
        {
            report.VisitorName = null;
            report.VisitorEmail = null;
        }

        await context.SaveChangesAsync(ct);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, clock);
        try
        {
            do
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var context = scope.ServiceProvider.GetRequiredService<GamersCommunityDbContext>();
                    await CleanAsync(context, clock.GetUtcNow().UtcDateTime, stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.Error(ex, "Could not remove the remains of deleted accounts; next attempt in {Delay}.", Interval);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host is stopping.
        }
    }
}
