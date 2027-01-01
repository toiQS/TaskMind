using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.BackgroundServices.Recruitment;

internal sealed class RecruitmentLifecycleBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<RecruitmentLifecycleBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) 
    {
        await ProcessSafelyAsync(stoppingToken);

        using var timer = new PeriodicTimer(PollingInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await ProcessSafelyAsync(stoppingToken);
    }

    private async Task ProcessSafelyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await ProcessAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Could not persist expired recruitment postings; retrying on the next interval.");
        }
        catch (DbException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Could not query expired recruitment postings; retrying on the next interval.");
        }
    }

    private async Task ProcessAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var nowUtc = DateTime.UtcNow;
        var expiredPostings = await db.JobPostings
            .Where(posting => posting.Progress == JobPostingStatus.Open && posting.ClosesAtUtc <= nowUtc)
            .ToListAsync(cancellationToken);

        var closedCount = 0;
        foreach (var posting in expiredPostings)
        {
            var result = posting.CloseIfExpired(nowUtc);
            if (!result.IsSuccess)
            {
                logger.LogError("Could not close expired job posting {JobPostingId}: {Reason}",
                    posting.Id, result.Message);
                continue;
            }

            closedCount++;
        }

        if (closedCount == 0)
            return;

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Closed {ExpiredPostingCount} expired job postings.", closedCount);
    }
}
