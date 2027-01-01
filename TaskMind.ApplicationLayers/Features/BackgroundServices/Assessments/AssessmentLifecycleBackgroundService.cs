using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.BackgroundServices.Assessments;

internal sealed class AssessmentLifecycleBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<AssessmentLifecycleBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromMinutes(1);
    private const int BatchSize = 100;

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
            logger.LogError(exception, "Could not persist expired assessment attempts; retrying on the next interval.");
        }
        catch (DbException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Could not query expired assessment attempts; retrying on the next interval.");
        }
    }

    private async Task ProcessAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var nowUtc = DateTime.UtcNow;
        var expiredAttempts = await db.TestAttempts
            .Where(attempt => attempt.Progress == AttemptStatus.InProgress && attempt.DeadlineUtc <= nowUtc)
            .OrderBy(attempt => attempt.DeadlineUtc)
            .Take(BatchSize)
            .Include(attempt => attempt.TestPaper)
                .ThenInclude(testPaper => testPaper.Questions)
                    .ThenInclude(question => question.Options)
            .Include(attempt => attempt.Answers)
            .ToListAsync(cancellationToken);
        if (expiredAttempts.Count == 0)
            return;

        var userIds = expiredAttempts.Select(attempt => attempt.UserId).Distinct().ToArray();
        var users = await db.Users
            .Where(user => userIds.Contains(user.Id))
            .Include(user => user.Skills)
            .ToDictionaryAsync(user => user.Id, cancellationToken);

        var submittedCount = 0;
        foreach (var attempt in expiredAttempts)
        {
            var submitted = attempt.Submit();
            if (!submitted.IsSuccess)
            {
                logger.LogError("Could not submit expired assessment attempt {AttemptId}: {Reason}",
                    attempt.Id, submitted.Message);
                continue;
            }

            submittedCount++;
            if (attempt.Progress != AttemptStatus.Graded)
                continue;
            if (!users.TryGetValue(attempt.UserId, out var user))
            {
                logger.LogError("Assessment attempt {AttemptId} references missing user {UserId}.",
                    attempt.Id, attempt.UserId);
                continue;
            }

            var applied = user.ApplyTestResult(attempt);
            if (!applied.IsSuccess)
                logger.LogError("Could not apply assessment result for attempt {AttemptId}: {Reason}",
                    attempt.Id, applied.Message);
        }

        if (submittedCount == 0)
            return;

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Submitted {ExpiredAttemptCount} expired assessment attempts.", submittedCount);
    }
}
