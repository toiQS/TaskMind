namespace TaskMind.ApplicationLayers.Features.Services.Assessments;

public sealed record AssessmentPaperSummary(Guid Id, Guid SkillId, string SkillName, string Category,
    string Level, string Title, int DurationMinutes, decimal PassPercent, int QuestionCount,
    bool IsApproved);
public sealed record AssessmentPaperDetails(AssessmentPaperSummary Paper,
    IReadOnlyList<AssessmentQuestionDetails> Questions);
public sealed record AssessmentQuestionDetails(Guid Id, string Content, string Type, decimal Points,
    Guid? BranchSkillId, IReadOnlyList<AssessmentOptionDetails> Options);
public sealed record AssessmentOptionDetails(Guid Id, string Content);
public sealed record AssessmentAttemptSummary(Guid Id, Guid TestPaperId, Guid UserId, string TestPaperTitle,
    string Status, decimal? ScorePercent, bool? IsPassed, DateTimeOffset DeadlineUtc);
public sealed record AssessmentAttemptDetails(Guid Id, Guid TestPaperId, Guid UserId, string TestPaperTitle,
    string Status, DateTimeOffset DeadlineUtc, decimal? ScorePercent, bool? IsPassed,
    IReadOnlyList<AssessmentAttemptAnswerDetails> Answers);
public sealed record AssessmentAttemptAnswerDetails(Guid QuestionId, string QuestionContent, string Type,
    IReadOnlyList<Guid> SelectedOptionIds, string? Text, string? FileId, string? FileName, decimal? Score);
