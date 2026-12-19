using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Education;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record CreateSchoolClassCommand(Guid SchoolId, ClassRequest Request)
    : IRequest<ServiceResult<ClassResult>>;

public sealed class CreateSchoolClassHandler
    : IRequestHandler<CreateSchoolClassCommand, ServiceResult<ClassResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CreateSchoolClassHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<ClassResult>> Handle(
        CreateSchoolClassCommand command, CancellationToken cancellationToken)
    {
        var actor = await OrganizationRules.GetCurrentAccount(_db, _session, cancellationToken);
        if (actor is not Admin && (actor is not AdminSchool schoolAdmin || schoolAdmin.SchoolId != command.SchoolId))
            return ServiceResult<ClassResult>.Forbidden();
        if (!await _db.Schools.AnyAsync(item => item.Id == command.SchoolId, cancellationToken))
            return ServiceResult<ClassResult>.NotFound("Không tìm thấy trường học.");
        if (command.Request.TeacherId.HasValue && !await _db.Teachers.AnyAsync(
                item => item.Id == command.Request.TeacherId.Value && item.SchoolId == command.SchoolId,
                cancellationToken))
            return ServiceResult<ClassResult>.Failure("Giáo viên không thuộc trường học này.");

        var created = SchoolClassEntity.Create(command.SchoolId, command.Request.Name,
            command.Request.Description, command.Request.TeacherId);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<ClassResult>.Failure(created.Message);
        _db.SchoolClasses.Add(created.Data);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<ClassResult>.Success(new ClassResult(created.Data.Id, created.Data.Name,
            created.Data.Description, created.Data.TeacherId, 0, created.Data.Status.ToString()), "Đã tạo lớp học.");
    }
}
