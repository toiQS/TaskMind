using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.ApplicationLayer.Models.Education;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record CreateSchoolDepartmentCommand(Guid SchoolId, AdminCategoryRequest Request)
    : IRequest<ServiceResult<SchoolDepartmentResult>>;

public sealed class CreateSchoolDepartmentHandler
    : IRequestHandler<CreateSchoolDepartmentCommand, ServiceResult<SchoolDepartmentResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CreateSchoolDepartmentHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<SchoolDepartmentResult>> Handle(
        CreateSchoolDepartmentCommand command, CancellationToken cancellationToken)
    {
        var actor = await OrganizationRules.GetCurrentAccount(_db, _session, cancellationToken);
        if (actor is not Admin && (actor is not AdminSchool schoolAdmin || schoolAdmin.SchoolId != command.SchoolId))
            return ServiceResult<SchoolDepartmentResult>.Forbidden();
        if (!await _db.Schools.AnyAsync(item => item.Id == command.SchoolId, cancellationToken))
            return ServiceResult<SchoolDepartmentResult>.NotFound("Không tìm thấy trường học.");
        var created = SchoolDepartment.Create(command.SchoolId, command.Request.Name, command.Request.Description);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<SchoolDepartmentResult>.Failure(created.Message);
        if (await _db.SchoolDepartments.AnyAsync(item => item.SchoolId == command.SchoolId &&
                item.Name == created.Data.Name, cancellationToken))
            return ServiceResult<SchoolDepartmentResult>.Failure("Khoa/bộ môn đã tồn tại.");

        _db.SchoolDepartments.Add(created.Data);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<SchoolDepartmentResult>.Success(new SchoolDepartmentResult(
            created.Data.Id, created.Data.SchoolId, created.Data.Name, created.Data.Description,
            created.Data.Status.ToString()), "Đã tạo khoa/bộ môn.");
    }
}
