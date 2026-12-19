using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Education;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Education;

public sealed record EvaluateStudentCommand(Guid StudentId, StudentEvaluationRequest Request)
    : IRequest<ServiceResult<StudentEvaluationResult>>;

public sealed class EvaluateStudentHandler
    : IRequestHandler<EvaluateStudentCommand, ServiceResult<StudentEvaluationResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public EvaluateStudentHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<StudentEvaluationResult>> Handle(
        EvaluateStudentCommand command, CancellationToken cancellationToken)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<StudentEvaluationResult>.Unauthorized();
        var evaluator = await _db.Accounts.SingleOrDefaultAsync(item => item.Id == accountId.Value, cancellationToken);
        if (evaluator is not Teacher teacher)
            return ServiceResult<StudentEvaluationResult>.Forbidden();
        var student = await _db.Students.AsNoTracking().Include(item => item.Profile)
            .SingleOrDefaultAsync(item => item.Id == command.StudentId, cancellationToken);
        if (student is null)
            return ServiceResult<StudentEvaluationResult>.NotFound("Không tìm thấy học viên.");
        if (student.SchoolId != teacher.SchoolId)
            return ServiceResult<StudentEvaluationResult>.Forbidden();

        var created = StudentEvaluation.Create(student.Id, evaluator.Id, command.Request.Criteria,
            command.Request.Score, command.Request.Feedback);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<StudentEvaluationResult>.Failure(created.Message);
        var published = created.Data.Publish();
        if (!published.IsSuccess)
            return ServiceResult<StudentEvaluationResult>.Failure(published.Message);
        _db.StudentEvaluations.Add(created.Data);
        await _db.SaveChangesAsync(cancellationToken);
        var studentName = string.Join(" ", new[] { student.Profile.FirstName, student.Profile.LastName }
            .Where(part => !string.IsNullOrWhiteSpace(part)));
        if (string.IsNullOrWhiteSpace(studentName))
            studentName = student.Profile.NickName;
        return ServiceResult<StudentEvaluationResult>.Success(new StudentEvaluationResult(
            created.Data.Id, student.Id, studentName, created.Data.Score, created.Data.Comment,
            created.Data.EvaluatedAtUtc), "Đã ghi nhận và công bố đánh giá.");
    }
}
