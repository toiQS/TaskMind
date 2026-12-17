using MediatR;
using ClosedXML.Excel;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.InfrastructorLayer.Datas;
using TaskMind.InfrastructorLayer.SeedingDatas;

namespace TaskMind.Testing;

[TestClass]
public sealed class ExcelSeedingServiceTests
{
    [TestMethod]
    public async Task EmptyDatabaseIsDetected()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings =>
                warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        await using var dbContext = new ApplicationDbContext(
            options,
            new TestSessionProvider(),
            new TestPublisher(),
            new EphemeralDataProtectionProvider(),
            NullLogger<ApplicationDbContext>.Instance);

        var service = new ExcelSeedingService(
            dbContext,
            new TestHostEnvironment(),
            NullLogger<ExcelSeedingService>.Instance);

        Assert.IsTrue(await service.IsDatabaseEmptyAsync());
    }

    [TestMethod]
    public async Task ExcelDataCanBeSeededWithoutDuplicateKeyConflict()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings =>
                warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        await using var dbContext = new ApplicationDbContext(
            options,
            new TestSessionProvider(),
            new TestPublisher(),
            new EphemeralDataProtectionProvider(),
            NullLogger<ApplicationDbContext>.Instance);

        var apiPath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "TaskMind.APIs"));
        var service = new ExcelSeedingService(
            dbContext,
            new TestHostEnvironment { ContentRootPath = apiPath },
            NullLogger<ExcelSeedingService>.Instance);

        await service.SeedAsync();

        Assert.IsFalse(await service.IsDatabaseEmptyAsync());
    }

    [TestMethod]
    public void AccountOrganizationIdsAreMappedFromExcel()
    {
        var rootPath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var excelPath = Path.Combine(
            rootPath,
            "TaskMind.InfrastructorLayer",
            "SeedingDatas",
            "TaskMind_Demo_Seeding_Data_Large.xlsx");

        using var workbook = new XLWorkbook(excelPath);
        var accounts = SeedingAccountData.Read(workbook.Worksheet("Accounts"));
        var adminCompany = accounts.OfType<AdminCompany>().First();

        Assert.AreNotEqual(Guid.Empty, adminCompany.CompanyId);
    }

    private sealed class TestSessionProvider : ICurrentSessionProvider
    {
        public Guid? GetUserId() => null;
    }

    private sealed class TestPublisher : IPublisher
    {
        public Task Publish(object notification, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task Publish<TNotification>(
            TNotification notification,
            CancellationToken cancellationToken = default)
            where TNotification : INotification =>
            Task.CompletedTask;
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string ApplicationName { get; set; } = "TaskMind.Testing";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public string EnvironmentName { get; set; } = "Development";
    }
}
