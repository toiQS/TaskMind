using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.BackgroundServices.Companies;

internal sealed class CompanyDissolutionBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<CompanyDissolutionBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromHours(1);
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
            logger.LogError(exception, "Could not persist company dissolutions; retrying on the next interval.");
        }
        catch (DbException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Could not query companies due for dissolution; retrying on the next interval.");
        }
    }

    private async Task ProcessAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var nowUtc = DateTime.UtcNow;
        var cutoffUtc = nowUtc.Subtract(DomainLayers.Entities.Company.DissolutionGracePeriod);
        var companies = await db.Companies
            .Where(company => company.Status != EntityStatus.Deleted &&
                company.DissolutionRequestedAt != null &&
                company.DissolutionRequestedAt <= cutoffUtc)
            .OrderBy(company => company.DissolutionRequestedAt)
            .Take(BatchSize)
            .Include(company => company.Members)
            .Include(company => company.Departments)
                .ThenInclude(department => department.Members)
            .Include(company => company.Chats)
                .ThenInclude(chat => chat.Members)
            .Include(company => company.Projects)
                .ThenInclude(project => project.Members)
            .Include(company => company.Projects)
                .ThenInclude(project => project.Project)
                    .ThenInclude(project => project.Milestones)
                        .ThenInclude(milestone => milestone.Requirements)
            .Include(company => company.Projects)
                .ThenInclude(project => project.Repository)
                    .ThenInclude(repository => repository!.Workspaces)
            .ToListAsync(cancellationToken);

        var finalizedCount = 0;
        foreach (var company in companies)
        {
            var result = company.FinalizeDissolution(nowUtc);
            if (!result.IsSuccess)
            {
                logger.LogError("Could not finalize company dissolution {CompanyId}: {Reason}",
                    company.Id, result.Message);
                continue;
            }

            finalizedCount++;
        }

        if (finalizedCount == 0)
            return;

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Finalized {DissolvedCompanyCount} company dissolutions.", finalizedCount);
    }
}
