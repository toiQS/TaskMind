using MediatR;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Features.Services.Assessments;

public sealed record AssessmentOptionInput(string Content, bool IsCorrect);
public sealed record CreateAssessmentPaperRequest(Guid SkillId, SkillLevel Level, string Title,
    int DurationMinutes, decimal PassPercent);
public sealed record AddAssessmentQuestionRequest(string Content, QuestionType Type, decimal Points,
    IReadOnlyList<AssessmentOptionInput>? Options = null, Guid? BranchSkillId = null);
public sealed record SaveAssessmentAnswerRequest(Guid QuestionId, IReadOnlyList<Guid>? OptionIds = null,
    string? Text = null, string? FileId = null, string? FileName = null);
public sealed record GradeAssessmentAnswerRequest(Guid QuestionId, decimal Score);

public sealed record ListAvailableAssessmentsQuery(int Page, int PageSize, Guid? SkillId)
    : IRequest<ServiceResult<PageResult<AssessmentPaperSummary>>>;
public sealed record ListMyAssessmentPapersQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<AssessmentPaperSummary>>>;
public sealed record CreateAssessmentPaperCommand(CreateAssessmentPaperRequest Request)
    : IRequest<ServiceResult<AssessmentPaperDetails>>;
public sealed record GetAssessmentPaperQuery(Guid AssessmentId)
    : IRequest<ServiceResult<AssessmentPaperDetails>>;
public sealed record AddAssessmentQuestionCommand(Guid AssessmentId, AddAssessmentQuestionRequest Request)
    : IRequest<ServiceResult<AssessmentQuestionDetails>>;
public sealed record RemoveAssessmentQuestionCommand(Guid AssessmentId, Guid QuestionId)
    : IRequest<ServiceResult>;
public sealed record ListPendingAssessmentPapersQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<AssessmentPaperSummary>>>;
public sealed record DecideAssessmentPaperCommand(Guid AssessmentId, bool Approve)
    : IRequest<ServiceResult>;
public sealed record StartAssessmentAttemptCommand(Guid AssessmentId)
    : IRequest<ServiceResult<AssessmentAttemptDetails>>;
public sealed record ListMyAssessmentAttemptsQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<AssessmentAttemptSummary>>>;
public sealed record ListAssessmentAttemptsQuery(Guid AssessmentId, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<AssessmentAttemptSummary>>>;
public sealed record GetAssessmentAttemptQuery(Guid AttemptId)
    : IRequest<ServiceResult<AssessmentAttemptDetails>>;
public sealed record SaveAssessmentAnswerCommand(Guid AttemptId, SaveAssessmentAnswerRequest Request)
    : IRequest<ServiceResult<AssessmentAttemptDetails>>;
public sealed record SubmitAssessmentAttemptCommand(Guid AttemptId)
    : IRequest<ServiceResult<AssessmentAttemptDetails>>;
public sealed record GradeAssessmentAnswerCommand(Guid AttemptId, GradeAssessmentAnswerRequest Request)
    : IRequest<ServiceResult<AssessmentAttemptDetails>>;
