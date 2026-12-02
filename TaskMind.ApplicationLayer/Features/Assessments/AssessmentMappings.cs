using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

internal static class AssessmentMappings
{
    public static TestPaperDto ToDto(TestPaper paper) => new()
    {
        Id = paper.Id,
        OwnerType = paper.OwnerType.ToString(),
        OwnerId = paper.OwnerId,
        Title = paper.Title,
        DurationMinutes = paper.DurationMinutes,
        Questions = paper.Questions.Select(ToDto).ToArray()
    };

    public static TestQuestionDto ToDto(TestQuestion question) => new()
    {
        Id = question.Id,
        Prompt = question.Prompt,
        Options = question.Options,
        Points = question.Points
    };

    public static SubmissionDto ToDto(Submission submission, string title) => new()
    {
        Id = submission.Id,
        TestPaperId = submission.TestPaperId,
        TestPaperTitle = title,
        UserId = submission.UserId,
        Score = submission.Score,
        SubmittedAtUtc = submission.SubmittedAtUtc,
        IsPassed = submission.Score >= 5m,
        IsGraded = submission.IsGraded
    };
}
