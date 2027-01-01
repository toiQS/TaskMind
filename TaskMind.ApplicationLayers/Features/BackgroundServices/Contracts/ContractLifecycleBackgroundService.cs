using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.BackgroundServices.Contracts;

internal sealed class ContractLifecycleBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<ContractLifecycleBackgroundService> logger) : BackgroundService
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
            logger.LogError(exception, "Could not persist contract lifecycle changes; retrying on the next interval.");
        }
        catch (DbException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Could not query contract lifecycle data; retrying on the next interval.");
        }
    }

    private async Task ProcessAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var nowUtc = DateTime.UtcNow;
        var reminderWindowEnd = nowUtc.AddDays(30);

        var expiredContracts = await db.Contracts
            .Where(contract => contract.Progress == ContractStatus.Active &&
                contract.ExpiryDateUtc != null && contract.ExpiryDateUtc <= nowUtc)
            .ToListAsync(cancellationToken);

        foreach (var contract in expiredContracts)
        {
            var result = contract.Expire(nowUtc);
            if (!result.IsSuccess)
                throw new InvalidOperationException(
                    $"Could not expire contract {contract.Id}: {result.Message}");
        }

        var expiringContracts = await db.Contracts
            .Where(contract => contract.Progress == ContractStatus.Active &&
                contract.ExpiryDateUtc > nowUtc && contract.ExpiryDateUtc <= reminderWindowEnd)
            .ToListAsync(cancellationToken);

        var notificationCount = 0;
        foreach (var contract in expiringContracts)
        {
            if (contract.DueReminder(nowUtc) is not { } days)
                continue;

            var added = AddNotifications(
                db, [contract.SignedByAUserId, contract.SignedByBUserId],
                "Hợp đồng sắp hết hạn",
                $"Hợp đồng {contract.ContractNumber} - {contract.Title} sẽ hết hạn trong {days} ngày.");
            if (added == 0)
            {
                logger.LogWarning("Contract {ContractId} is due for a reminder but has no signatory to notify.",
                    contract.Id);
                continue;
            }

            notificationCount += added;
            contract.MarkReminded(days);
        }

        var expiringLicenses = await db.ProjectLicenses
            .Where(license => license.EndsAtUtc > nowUtc && license.EndsAtUtc <= reminderWindowEnd)
            .ToListAsync(cancellationToken);
        var dueLicenses = expiringLicenses
            .Where(license => license.DueReminder(nowUtc) is not null)
            .ToList();

        var economicContractIds = dueLicenses
            .Select(license => license.ContractId)
            .Distinct()
            .ToArray();
        var economicContracts = await db.EconomicContracts
            .Where(contract => economicContractIds.Contains(contract.Id))
            .ToDictionaryAsync(contract => contract.Id, cancellationToken);

        foreach (var license in dueLicenses)
        {
            if (license.DueReminder(nowUtc) is not { } days)
                continue;
            if (!economicContracts.TryGetValue(license.ContractId, out var contract))
                throw new InvalidOperationException(
                    $"Project license {license.Id} references missing economic contract {license.ContractId}.");

            var added = AddNotifications(
                db, [contract.SignedByAUserId, contract.SignedByBUserId],
                "Quyền sử dụng dự án sắp hết hạn",
                $"Quyền sử dụng dự án {license.CompanyProjectId} sẽ hết hạn trong {days} ngày.");
            if (added == 0)
            {
                logger.LogWarning(
                    "Project license {ProjectLicenseId} is due for a reminder but has no signatory to notify.",
                    license.Id);
                continue;
            }

            notificationCount += added;
            license.MarkReminded(days);
        }

        if (expiredContracts.Count == 0 && notificationCount == 0)
            return;

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Processed {ExpiredContractCount} expired contracts and queued {ReminderCount} lifecycle notifications.",
            expiredContracts.Count, notificationCount);
    }

    private static int AddNotifications(
        IApplicationDbContext db,
        IEnumerable<Guid?> recipientIds,
        string title,
        string message)
    {
        var addedCount = 0;
        foreach (var recipientId in recipientIds.Where(id => id.HasValue)
                     .Select(id => id.GetValueOrDefault()).Distinct())
        {
            var result = Notification.Create(recipientId, title, message);
            if (!result.IsSuccess || result.Data is null)
                throw new InvalidOperationException(
                    $"Could not create contract lifecycle notification: {result.Message}");

            db.Notifications.Add(result.Data);
            addedCount++;
        }

        return addedCount;
    }
}
