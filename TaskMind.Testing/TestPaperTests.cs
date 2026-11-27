using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class TestPaperTests
{
    [TestMethod]
    public void Create_WithValidData_ReturnsSuccessAndTrimsTitle()
    {
        var result = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "  C# Basics  ", 45);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("C# Basics", result.Data.Title);
        Assert.AreEqual(45, result.Data.DurationMinutes);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void Create_WithBlankTitle_ReturnsFailure(string title)
    {
        var result = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), title, 45);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Tiêu đề bài kiểm tra không được để trống.", result.Message);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void Create_WithNonPositiveDuration_ReturnsFailure(int duration)
    {
        var result = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "C# Basics", duration);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Thời gian làm bài phải lớn hơn 0.", result.Message);
    }

    [TestMethod]
    public void Create_WithEmptyOwnerId_ReturnsFailure()
    {
        var result = TestPaper.Create(TestOwnerType.School, Guid.Empty, "C# Basics", 45);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("OwnerId không hợp lệ.", result.Message);
    }

    [TestMethod]
    public void Create_WithUndefinedOwnerType_ReturnsFailure()
    {
        var invalidOwnerType = (TestOwnerType)999;

        var result = TestPaper.Create(invalidOwnerType, Guid.NewGuid(), "C# Basics", 45);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Loại chủ sở hữu bài kiểm tra không hợp lệ.", result.Message);
    }

    [TestMethod]
    public void AddQuestion_WithValidData_AddsQuestion()
    {
        var paper = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "C# Basics", 45).Data;
        var options = new[] { "A", "B", "C", "D" };

        var result = paper.AddQuestion("Which keyword defines a class?", options, 2, 5m);

        Assert.IsTrue(result.IsSuccess);
        Assert.HasCount(1, paper.Questions);
        Assert.AreEqual("Which keyword defines a class?", result.Data.Prompt);
        Assert.AreEqual(2, result.Data.CorrectOptionIndex);
    }

    [TestMethod]
    public void AddQuestion_WithDuplicateOptions_ReturnsFailure()
    {
        var paper = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "C# Basics", 45).Data;

        var result = paper.AddQuestion("Question?", new[] { "A", "A", "C", "D" }, 0, 5m);

        Assert.IsFalse(result.IsSuccess);
        Assert.IsEmpty(paper.Questions);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(4)]
    public void AddQuestion_WithInvalidCorrectIndex_ReturnsFailure(int index)
    {
        var paper = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "C#", 45).Data;

        var result = paper.AddQuestion("Question?", new[] { "A", "B", "C", "D" }, index, 5m);

        Assert.IsFalse(result.IsSuccess);
    }

    [TestMethod]
    public void AddQuestion_WithInvalidPoints_ReturnsFailure()
    {
        var paper = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "C#", 45).Data;

        foreach (var points in new[] { 0m, -1m, 11m })
        {
            var result = paper.AddQuestion("Question?", new[] { "A", "B", "C", "D" }, 0, points);

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Điểm câu hỏi phải lớn hơn 0 và không vượt quá 10.", result.Message);
        }
    }

    [TestMethod]
    public void AddQuestion_WithBlankPrompt_ReturnsFailure()
    {
        var paper = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "C#", 45).Data;

        var result = paper.AddQuestion("   ", new[] { "A", "B", "C", "D" }, 0, 5m);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Nội dung câu hỏi không được để trống.", result.Message);
    }

    [TestMethod]
    [DataRow(3)]
    [DataRow(5)]
    public void AddQuestion_WithNotFourOptions_ReturnsFailure(int optionCount)
    {
        var paper = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "C#", 45).Data;
        var options = Enumerable.Range(1, optionCount).Select(index => $"Option {index}").ToArray();

        var result = paper.AddQuestion("Question?", options, 0, 5m);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Mỗi câu hỏi phải có đúng 4 lựa chọn khác nhau.", result.Message);
    }

    [TestMethod]
    public void RemoveQuestion_WithExistingId_RemovesQuestion()
    {
        var paper = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "C#", 45).Data;
        var question = paper.AddQuestion("Question?", new[] { "A", "B", "C", "D" }, 0, 5m).Data;

        var result = paper.RemoveQuestion(question.Id);

        Assert.IsTrue(result.IsSuccess);
        Assert.IsEmpty(paper.Questions);
    }

    [TestMethod]
    public void RemoveQuestion_WithUnknownId_ReturnsFailure()
    {
        var paper = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "C#", 45).Data;

        var result = paper.RemoveQuestion(Guid.NewGuid());

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Không tìm thấy câu hỏi.", result.Message);
    }

    [TestMethod]
    public void CalculateScore_CountsCorrectAnswersAndNormalizesToTen()
    {
        var paper = TestPaper.Create(TestOwnerType.School, Guid.NewGuid(), "C#", 45).Data;
        var first = paper.AddQuestion("First?", new[] { "A", "B", "C", "D" }, 0, 5m).Data;
        var second = paper.AddQuestion("Second?", new[] { "A", "B", "C", "D" }, 1, 5m).Data;
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;
        submission.SaveAnswers(paper, new[]
        {
            new SubmissionAnswerInput(first.Id, 0),
            new SubmissionAnswerInput(second.Id, 3)
        });

        var score = paper.CalculateScore(submission.Answers);

        Assert.AreEqual(5m, score);
    }

    [TestMethod]
    public void CalculateScore_WithNoQuestions_ReturnsZero()
    {
        var paper = TestPaper.Create(TestOwnerType.School, Guid.NewGuid(), "C#", 45).Data;

        var score = paper.CalculateScore(Array.Empty<SubmissionAnswer>());

        Assert.AreEqual(0m, score);
    }

    [TestMethod]
    public void CalculateScore_WithMissingAnswers_ReturnsZero()
    {
        var paper = TestPaper.Create(TestOwnerType.School, Guid.NewGuid(), "C#", 45).Data;
        paper.AddQuestion("First?", new[] { "A", "B", "C", "D" }, 0, 5m);
        paper.AddQuestion("Second?", new[] { "A", "B", "C", "D" }, 1, 5m);

        var score = paper.CalculateScore(Array.Empty<SubmissionAnswer>());

        Assert.AreEqual(0m, score);
    }

    [TestMethod]
    public void CalculateScore_WithAllAnswersCorrect_ReturnsTen()
    {
        var paper = TestPaper.Create(TestOwnerType.School, Guid.NewGuid(), "C#", 45).Data;
        var first = paper.AddQuestion("First?", new[] { "A", "B", "C", "D" }, 0, 5m).Data;
        var second = paper.AddQuestion("Second?", new[] { "A", "B", "C", "D" }, 1, 5m).Data;
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;
        submission.SaveAnswers(paper, new[]
        {
            new SubmissionAnswerInput(first.Id, 0),
            new SubmissionAnswerInput(second.Id, 1)
        });

        var score = paper.CalculateScore(submission.Answers);

        Assert.AreEqual(10m, score);
    }

    [TestMethod]
    public void UpdateDetails_WithValidData_UpdatesBothValues()
    {
        var paper = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "Old", 30).Data;

        var result = paper.UpdateDetails("  New title  ", 60);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("New title", paper.Title);
        Assert.AreEqual(60, paper.DurationMinutes);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void UpdateDetails_WithBlankTitle_ReturnsFailure(string title)
    {
        var paper = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "Old", 30).Data;

        var result = paper.UpdateDetails(title, 60);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Old", paper.Title);
        Assert.AreEqual(30, paper.DurationMinutes);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-5)]
    public void UpdateDetails_WithInvalidDuration_ReturnsFailure(int duration)
    {
        var paper = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "Old", 30).Data;

        var result = paper.UpdateDetails("New title", duration);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Old", paper.Title);
        Assert.AreEqual(30, paper.DurationMinutes);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-5)]
    public void UpdateDuration_WithInvalidDuration_ReturnsFailure(int duration)
    {
        var paper = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "C#", 30).Data;

        var result = paper.UpdateDuration(duration);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(30, paper.DurationMinutes);
    }

    [TestMethod]
    public void UpdateDuration_WithValidDuration_UpdatesValue()
    {
        var paper = TestPaper.Create(TestOwnerType.Company, Guid.NewGuid(), "C#", 30).Data;

        var result = paper.UpdateDuration(90);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(90, paper.DurationMinutes);
    }
}
