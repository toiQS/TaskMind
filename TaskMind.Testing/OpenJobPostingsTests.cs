using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Features.Recruitment;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class OpenJobPostingsTests
{
    private ApplicationLayerTestDbContext _db = null!;

    [TestInitialize]
    public void Initialize()
    {
        var options = new DbContextOptionsBuilder<ApplicationLayerTestDbContext>()
            .UseInMemoryDatabase($"TaskMind.OpenJobs.{Guid.NewGuid()}")
            .Options;
        _db = new ApplicationLayerTestDbContext(options);
    }

    [TestCleanup]
    public void Cleanup() => _db.Dispose();

    [TestMethod]
    [DataRow(0, 20)]
    [DataRow(1, 101)]
    public async Task ListOpenJobPostings_RejectsInvalidPaging(int page, int pageSize)
    {
        var handler = new ListOpenJobPostingsHandler(_db);

        var result = await handler.Handle(
            new ListOpenJobPostingsQuery(page, pageSize),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
    }

    [TestMethod]
    public async Task ListOpenJobPostings_ReturnsOnlyOpenJobsFromVerifiedActiveCompanies()
    {
        var company = Company.Create(
            "Verified Company",
            "1234567890",
            "Technology",
            "jobs@example.com",
            "0900000000",
            Guid.NewGuid()).Data!;
        company.Verify();
        _db.Companies.Add(company);

        var openPosting = JobPosting.Create(company.Id, "Open position").Data!;
        openPosting.Open();
        var closedPosting = JobPosting.Create(company.Id, "Closed position").Data!;
        _db.JobPostings.AddRange(openPosting, closedPosting);

        var unverifiedCompany = Company.Create(
            "Unverified Company",
            "1234567891",
            "Technology",
            "other@example.com",
            "0900000001",
            Guid.NewGuid()).Data!;
        _db.Companies.Add(unverifiedCompany);
        var hiddenPosting = JobPosting.Create(unverifiedCompany.Id, "Hidden position").Data!;
        hiddenPosting.Open();
        _db.JobPostings.Add(hiddenPosting);
        await _db.SaveChangesAsync();

        var handler = new ListOpenJobPostingsHandler(_db);
        var result = await handler.Handle(
            new ListOpenJobPostingsQuery(),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(1, result.Data!.TotalCount);
        Assert.AreEqual("Open position", result.Data.Items.Single().Title);
        Assert.AreEqual(company.CompanyName, result.Data.Items.Single().CompanyName);
        Assert.AreEqual(JobPostingStatus.Open.ToString(), result.Data.Items.Single().Status);
    }
}
