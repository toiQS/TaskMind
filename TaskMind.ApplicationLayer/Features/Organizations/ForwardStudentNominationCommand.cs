using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to forward a student nomination.</summary>
public sealed record ForwardStudentNominationCommand(
    Guid SchoolId,
    Guid NominationId,
    Guid CompanyId)
    : IRequest<ServiceResult>;

/// <summary>Handles student nomination workflows.</summary>
public sealed partial class StudentNominationHandlers : IRequestHandler<ForwardStudentNominationCommand, ServiceResult>
{
    /// <summary>Processes the request to forward student nomination.</summary>
    public async Task<ServiceResult> Handle(ForwardStudentNominationCommand command, CancellationToken ct)
    {
        var actor = await CurrentAccount(ct);
        if (actor is not AdminSchool admin || admin.SchoolId != command.SchoolId)
            return ServiceResult.Forbidden();
        if (!await _db.Schools.AnyAsync(item =>
                item.Id == command.SchoolId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden();
        var nomination = await _db.StudentNominations.SingleOrDefaultAsync(item =>
            item.Id == command.NominationId && item.SchoolId == command.SchoolId, ct);
        if (nomination is null) return ServiceResult.NotFound("Không tìm thấy đề cử.");
        var company = await _db.Companies.SingleOrDefaultAsync(item =>
            item.Id == command.CompanyId &&
            item.IsVerified && item.Status == EntityStatus.Active, ct);
        if (company is null) return ServiceResult.NotFound("Không tìm thấy doanh nghiệp đang hoạt động.");
        if (await _db.StudentNominations.AnyAsync(item =>
                item.Id != nomination.Id &&
                item.SchoolId == nomination.SchoolId &&
                item.StudentId == nomination.StudentId &&
                item.TargetCompanyId == company.Id &&
                item.TargetPosition.ToLower() == nomination.TargetPosition.ToLower() &&
                item.WorkflowStatus != StudentNominationStatus.Rejected, ct))
            return ServiceResult.Failure("Đã tồn tại đề cử còn hiệu lực tới doanh nghiệp này.");
        var result = nomination.ForwardToCompany(company.Id);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã chuyển tiếp đề cử tới doanh nghiệp.");
    }
}
