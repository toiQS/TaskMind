using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Education;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Education;

public sealed record ListStudentEvaluationsQuery(Guid StudentId)
    : IRequest<ServiceResult<PageResult<StudentEvaluationResult>>>;

public sealed class ListStudentEvaluationsHandler
    : IRequestHandler<ListStudentEvaluationsQuery, ServiceResult<PageResult<StudentEvaluationResult>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListStudentEvaluationsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<PageResult<StudentEvaluationResult>>> Handle(
        ListStudentEvaluationsQuery query, CancellationToken cancellationToken)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<PageResult<StudentEvaluationResult>>.Unauthorized();
        var actor = await _db.Accounts.SingleOrDefaultAsync(item => item.Id == accountId.Value, cancellationToken);
        var student = await _db.Students.AsNoTracking().Include(item => item.Profile)
            .SingleOrDefaultAsync(item => item.Id == query.StudentId, cancellationToken);
        if (actor is null || student is null)
            return ServiceResult<PageResult<StudentEvaluationResult>>.NotFound("Không tìm thấy tài khoản hoặc học viên.");
        var isAuthorized = actor is Admin || actor is AdminSchool schoolAdmin && schoolAdmin.SchoolId == student.SchoolId ||
            actor is Teacher teacher && teacher.SchoolId == student.SchoolId ||
            actor is Student currentStudent && currentStudent.Id == student.Id;
        if (!isAuthorized)
            return ServiceResult<PageResult<StudentEvaluationResult>>.Forbidden();

        var rows = await _db.StudentEvaluations.AsNoTracking()
            .Where(item => item.StudentId == student.Id &&
                (item.EvaluationStatus == StudentEvaluationStatus.Published || item.EvaluatorAccountId == accountId.Value))
            .OrderByDescending(item => item.EvaluatedAtUtc)
            .Select(item => new StudentEvaluationResult(item.Id, item.StudentId,
                student.Profile.FirstName + " " + student.Profile.LastName,
                item.Score, item.Comment, item.EvaluatedAtUtc))
            .ToArrayAsync(cancellationToken);
        return ServiceResult<PageResult<StudentEvaluationResult>>.Success(
            new PageResult<StudentEvaluationResult>(rows, 1, rows.Length, rows.Length));
    }
}
