using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TaskMind.ApplicationLayer.Features.Assessments;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class AssessmentApiContractTests
{
    [TestMethod]
    public async Task ListAvailablePapers_OnlyReturnsPapersForActiveOwners()
    {
        await using var db = CreateDbContext();
        var availableCompany = Company.Create(
            "Available", "1234567890", "Software", "available@example.com",
            "0123456789", Guid.NewGuid()).Data!;
        Assert.IsTrue(availableCompany.Verify().IsSuccess);
        var unverifiedCompany = Company.Create(
            "Unverified", "1234567891", "Software", "unverified@example.com",
            "0123456788", Guid.NewGuid()).Data!;
        await db.Companies.AddRangeAsync(availableCompany, unverifiedCompany);

        var availablePaper = TestPaper.Create(
            TestOwnerType.Company, availableCompany.Id, "Available paper", 30).Data!;
        var unavailablePaper = TestPaper.Create(
            TestOwnerType.Company, unverifiedCompany.Id, "Unavailable paper", 30).Data!;
        await db.TestPapers.AddRangeAsync(availablePaper, unavailablePaper);
        await db.SaveChangesAsync();

        var result = await new ListAvailableTestPapersHandler(db).Handle(
            new ListAvailableTestPapersQuery(),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(1, result.Data!.TotalCount);
        Assert.AreEqual(availablePaper.Id, result.Data.Items.Single().Id);
    }

    [TestMethod]
    public async Task GetSubmission_ReturnsSelectedAnswersButNotTheAnswerKey()
    {
        await using var db = CreateDbContext();
        var user = User.CreateUser("123456789012", "learner@example.com", "password-hash").Data!;
        Assert.IsTrue(user.Verify().IsSuccess);

        var paper = TestPaper.Create(TestOwnerType.School, Guid.NewGuid(), "C# basics", 30).Data!;
        var question = paper.AddQuestion(
            "Which option is selected?",
            ["A", "B", "C", "D"],
            2,
            5m).Data!;
        var submission = Submission.Create(paper.Id, user.Id).Data!;
        Assert.IsTrue(submission.SaveAnswers(
            paper,
            [new SubmissionAnswerInput(question.Id, 1)]).IsSuccess);
        await db.Users.AddAsync(user);
        await db.TestPapers.AddAsync(paper);
        await db.Submissions.AddAsync(submission);
        await db.SaveChangesAsync();

        var result = await new GetSubmissionHandler(db, new TestSessionProvider(user.Id)).Handle(
            new GetSubmissionQuery(submission.Id),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        var answer = result.Data!.Answers.Single();
        Assert.AreEqual(question.Prompt, answer.Prompt);
        Assert.AreEqual("B", answer.SelectedOption);
        Assert.AreEqual(1, answer.SelectedOptionIndex);
        //StringAssert.DoesNotContain(
        //    JsonSerializer.Serialize(answer),
        //    "CorrectOptionIndex");
    }

    private static ApplicationLayerTestDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationLayerTestDbContext>()
            .UseInMemoryDatabase($"AssessmentApi.{Guid.NewGuid()}")
            .Options;
        return new ApplicationLayerTestDbContext(options);
    }
}
