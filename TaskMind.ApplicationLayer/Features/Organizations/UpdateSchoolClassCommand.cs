using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Education;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record UpdateSchoolClassCommand(Guid SchoolId, Guid ClassId, ClassRequest Request)
    : IRequest<ServiceResult<ClassResult>>;

public sealed class UpdateSchoolClassHandler
    : IRequestHandler<UpdateSchoolClassCommand, ServiceResult<ClassResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public UpdateSchoolClassHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<ClassResult>> Handle(
        UpdateSchoolClassCommand command, CancellationToken cancellationToken)
    {
        var actor = await OrganizationRules.GetCurrentAccount(_db, _session, cancellationToken);
        if (actor is not Admin && (actor is not AdminSchool schoolAdmin || schoolAdmin.SchoolId != command.SchoolId))
            return ServiceResult<ClassResult>.Forbidden();
        var schoolClass = await _db.SchoolClasses.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.ClassId && item.SchoolId == command.SchoolId,
                cancellationToken);
        if (schoolClass is null)
            return ServiceResult<ClassResult>.NotFound("Không tìm thấy lớp học.");
        if (command.Request.TeacherId.HasValue && !await _db.Teachers.AnyAsync(
                item => item.Id == command.Request.TeacherId.Value && item.SchoolId == command.SchoolId,
                cancellationToken))
            return ServiceResult<ClassResult>.Failure("Giáo viên không thuộc trường học này.");
        var updated = schoolClass.Update(command.Request.Name, command.Request.Description, command.Request.TeacherId);
        if (!updated.IsSuccess)
            return ServiceResult<ClassResult>.Failure(updated.Message);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<ClassResult>.Success(new ClassResult(schoolClass.Id, schoolClass.Name,
            schoolClass.Description, schoolClass.TeacherId, schoolClass.Members.Count, schoolClass.Status.ToString()),
            "Đã cập nhật lớp học.");
    }
}
