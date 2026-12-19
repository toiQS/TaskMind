using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Assessments;

internal static class AssessmentMappings
{
    /// <summary>Maps a test paper and its questions to the assessment response shape.</summary>
    public static TestPaperDto ToDto(TestPaper paper) => new()
    {
        Id = paper.Id,
        OwnerType = paper.OwnerType.ToString(),
        OwnerId = paper.OwnerId,
        Title = paper.Title,
        Description = paper.Description,
        Category = paper.Category,
        DurationMinutes = paper.DurationMinutes,
        DueAtUtc = paper.DueAtUtc,
        QuestionCount = paper.Questions.Count,
        Status = paper.Status.ToString(),
        Questions = paper.Questions.Select(ToDto).ToArray()
    };

    /// <summary>Maps a test question's prompt, choices, and score value to a response DTO.</summary>
    public static TestQuestionDto ToDto(TestQuestion question) => new()
    {
        Id = question.Id,
        Prompt = question.Prompt,
        Options = question.Options,
        Points = question.Points
    };

    /// <summary>Maps a submission and its paper title to the learner-facing response shape.</summary>
    public static SubmissionDto ToDto(
        Submission submission,
        TestPaper paper,
        IReadOnlyCollection<TestQuestion>? questions = null) => new()
    {
        Id = submission.Id,
        TestPaperId = paper.Id,
        TestPaperTitle = paper.Title,
        UserId = submission.UserId,
        Score = submission.Score,
        SubmittedAtUtc = submission.SubmittedAtUtc,
        IsPassed = submission.Score >= 5m,
        IsGraded = submission.IsGraded,
        Answers = submission.Answers.Select(answer =>
        {
            var question = questions?.FirstOrDefault(item => item.Id == answer.QuestionId);
            var options = question?.Options.ToArray() ?? Array.Empty<string>();
            return new SubmissionAnswerDto
            {
                QuestionId = answer.QuestionId,
                Prompt = question?.Prompt ?? string.Empty,
                Options = options,
                SelectedOptionIndex = answer.SelectedOptionIndex,
                SelectedOption = answer.SelectedOptionIndex >= 0 &&
                                 answer.SelectedOptionIndex < options.Length
                    ? options[answer.SelectedOptionIndex]
                    : string.Empty
            };
        }).ToArray()
    };
}
