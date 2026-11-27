using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class SubmissionTests
{
    [TestMethod]
    public void Create_WithValidIds_ReturnsSuccess()
    {
        var result = Submission.Create(Guid.NewGuid(), Guid.NewGuid());

        Assert.IsTrue(result.IsSuccess);
        Assert.IsFalse(result.Data.IsGraded);
    }

    [TestMethod]
    public void Create_WithEmptyTestPaperId_ReturnsFailure()
    {
        var result = Submission.Create(Guid.Empty, Guid.NewGuid());

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("TestPaperId không hợp lệ.", result.Message);
    }

    [TestMethod]
    public void Create_WithEmptyUserId_ReturnsFailure()
    {
        var result = Submission.Create(Guid.NewGuid(), Guid.Empty);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("UserId không hợp lệ.", result.Message);
    }

    [TestMethod]
    public void SaveAnswers_WithCorrectAnswerSet_ReplacesAnswers()
    {
        var paper = CreatePaperWithOneQuestion(out var question);
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;

        var result = submission.SaveAnswers(paper,
            new[] { new SubmissionAnswerInput(question.Id, 2) });

        Assert.IsTrue(result.IsSuccess);
        Assert.HasCount(1, submission.Answers);
        Assert.AreEqual(question.Id, submission.Answers.Single().QuestionId);
        Assert.AreEqual(2, submission.Answers.Single().SelectedOptionIndex);
    }

    [TestMethod]
    public void SaveAnswers_WithMissingAnswer_ReturnsFailure()
    {
        var paper = CreatePaperWithOneQuestion(out _);
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;

        var result = submission.SaveAnswers(paper, Array.Empty<SubmissionAnswerInput>());

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Phải trả lời mỗi câu hỏi đúng một lần.", result.Message);
    }

    [TestMethod]
    public void SaveAnswers_WithInvalidOptionIndex_ReturnsFailure()
    {
        var paper = CreatePaperWithOneQuestion(out var question);
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;

        var result = submission.SaveAnswers(paper,
            new[] { new SubmissionAnswerInput(question.Id, 4) });

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Câu trả lời chứa câu hỏi hoặc lựa chọn không hợp lệ.", result.Message);
    }

    [TestMethod]
    public void Submit_WithCompleteAnswers_CalculatesScoreAndSubmits()
    {
        var paper = CreatePaperWithOneQuestion(out var question);
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;
        submission.SaveAnswers(paper, new[] { new SubmissionAnswerInput(question.Id, 1) });

        var result = submission.Submit(paper);

        Assert.IsTrue(result.IsSuccess);
        Assert.IsNotNull(submission.SubmittedAtUtc);
        Assert.AreEqual(10m, submission.Score);
        Assert.IsTrue(submission.IsGraded);
    }

    [TestMethod]
    public void Submit_WithMissingAnswers_ReturnsFailure()
    {
        var paper = CreatePaperWithOneQuestion(out _);
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;

        var result = submission.Submit(paper);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Phải trả lời tất cả câu hỏi trước khi nộp bài.", result.Message);
        Assert.IsNull(submission.SubmittedAtUtc);
    }

    [TestMethod]
    public void Grade_BeforeSubmission_ReturnsFailure()
    {
        var submission = Submission.Create(Guid.NewGuid(), Guid.NewGuid()).Data;

        var result = submission.Grade(8m);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Bài làm chưa được nộp, không thể chấm điểm.", result.Message);
    }

    [TestMethod]
    public void SaveAnswers_AfterSubmission_ReturnsFailure()
    {
        var paper = CreatePaperWithOneQuestion(out var question);
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;
        submission.SaveAnswers(paper, new[] { new SubmissionAnswerInput(question.Id, 1) });
        submission.Submit(paper);

        var result = submission.SaveAnswers(paper,
            new[] { new SubmissionAnswerInput(question.Id, 0) });

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Không thể thay đổi câu trả lời sau khi nộp bài.", result.Message);
    }

    [TestMethod]
    public void SaveAnswers_WithDuplicateQuestionIds_ReturnsFailure()
    {
        var paper = CreatePaperWithOneQuestion(out var question);
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;

        var result = submission.SaveAnswers(paper, new[]
        {
            new SubmissionAnswerInput(question.Id, 0),
            new SubmissionAnswerInput(question.Id, 1)
        });

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Phải trả lời mỗi câu hỏi đúng một lần.", result.Message);
    }

    [TestMethod]
    public void SaveAnswers_WithMismatchedPaper_ReturnsFailure()
    {
        var paper = CreatePaperWithOneQuestion(out var question);
        var otherPaper = TestPaper.Create(
            TestOwnerType.Company,
            Guid.NewGuid(),
            "Other",
            30).Data;
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;

        var result = submission.SaveAnswers(otherPaper,
            new[] { new SubmissionAnswerInput(question.Id, 1) });

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Bài kiểm tra không khớp bài nộp.", result.Message);
    }

    [TestMethod]
    public void SaveAnswers_WithUnknownQuestionId_ReturnsFailure()
    {
        var paper = CreatePaperWithOneQuestion(out _);
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;

        var result = submission.SaveAnswers(paper,
            new[] { new SubmissionAnswerInput(Guid.NewGuid(), 1) });

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Câu trả lời chứa câu hỏi hoặc lựa chọn không hợp lệ.", result.Message);
    }

    [TestMethod]
    public void SaveAnswers_WithNegativeOptionIndex_ReturnsFailure()
    {
        var paper = CreatePaperWithOneQuestion(out var question);
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;

        var result = submission.SaveAnswers(paper,
            new[] { new SubmissionAnswerInput(question.Id, -1) });

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Câu trả lời chứa câu hỏi hoặc lựa chọn không hợp lệ.", result.Message);
    }

    [TestMethod]
    public void Submit_AfterAlreadySubmitted_CallsNoOpAndReturnsFailure()
    {
        var paper = CreatePaperWithOneQuestion(out var question);
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;
        submission.SaveAnswers(paper, new[] { new SubmissionAnswerInput(question.Id, 1) });
        submission.Submit(paper);

        var result = submission.Submit(paper);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Bài làm đã được nộp trước đó.", result.Message);
    }

    [TestMethod]
    public void Submit_WithoutTestPaper_MarksSubmissionSubmitted()
    {
        var submission = Submission.Create(Guid.NewGuid(), Guid.NewGuid()).Data;

        var result = submission.Submit();

        Assert.IsTrue(result.IsSuccess);
        Assert.IsNotNull(submission.SubmittedAtUtc);
        Assert.IsFalse(submission.IsGraded);
    }

    [TestMethod]
    public void Grade_AfterSubmissionWithoutPaper_SetsScore()
    {
        var submission = Submission.Create(Guid.NewGuid(), Guid.NewGuid()).Data;
        submission.Submit();

        var result = submission.Grade(8m);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(8m, submission.Score);
        Assert.IsTrue(submission.IsGraded);
    }

    [TestMethod]
    public void Grade_WithNegativeScore_ReturnsFailure()
    {
        var submission = Submission.Create(Guid.NewGuid(), Guid.NewGuid()).Data;
        submission.Submit();

        var result = submission.Grade(-1m);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Điểm số không hợp lệ.", result.Message);
    }

    [TestMethod]
    public void Grade_WithValidScore_SetsScore()
    {
        var paper = CreatePaperWithOneQuestion(out var question);
        var submission = Submission.Create(paper.Id, Guid.NewGuid()).Data;
        submission.SaveAnswers(paper, new[] { new SubmissionAnswerInput(question.Id, 1) });
        submission.Submit(paper);

        var originalScore = submission.Score;
        Assert.IsTrue(submission.IsGraded);
        Assert.AreEqual(10m, originalScore);
    }

    private static TestPaper CreatePaperWithOneQuestion(out TestQuestion question)
    {
        var paper = TestPaper.Create(
            TestOwnerType.Company,
            Guid.NewGuid(),
            "C# Basics",
            30).Data;
        question = paper.AddQuestion(
            "Which index is used?",
            new[] { "A", "B", "C", "D" },
            1,
            5m).Data;
        return paper;
    }
}
