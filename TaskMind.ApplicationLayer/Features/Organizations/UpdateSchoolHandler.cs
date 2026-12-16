using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the school updates workflow.</summary>
public sealed class UpdateSchoolHandler : IRequestHandler<UpdateSchoolCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public UpdateSchoolHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to update a school.</summary>
    public async Task<ServiceResult> Handle(UpdateSchoolCommand command, CancellationToken ct)
    {
        var account = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (account is not AdminSchool admin ||
            admin.SchoolId != command.SchoolId ||
            !admin.IsVerified ||
            admin.Status != EntityStatus.Active)
            return ServiceResult.Forbidden("Chỉ quản trị viên của cơ sở đào tạo đó mới có thể cập nhật thông tin.");
        var school = await _db.Schools.SingleOrDefaultAsync(item => item.Id == command.SchoolId, ct);
        if (school is null) return ServiceResult.NotFound("Không tìm thấy cơ sở đào tạo.");
        var email = command.Request.Email?.Trim().ToLowerInvariant();
        if (!OrganizationRules.IsValidEmail(email))
            return ServiceResult.Failure("Email cơ sở đào tạo không hợp lệ.");
        if (string.IsNullOrWhiteSpace(command.Request.Field) ||
            string.IsNullOrWhiteSpace(command.Request.Phone) ||
            !OrganizationRules.IsAddressValid(command.Request.Address))
            return ServiceResult.Failure("Lĩnh vực, số điện thoại và địa chỉ cơ sở đào tạo là bắt buộc.");
        if (await _db.Schools.AnyAsync(item => item.Id != school.Id && item.Email.ToUpper() == email!.ToUpper(), ct))
            return ServiceResult.Failure("Email cơ sở đào tạo đã được sử dụng.");
        var updated = school.UpdateDetails(command.Request.Name, command.Request.Field, email!,
            command.Request.Phone, OrganizationRules.ToAddress(command.Request.Address));
        if (!updated.IsSuccess) return ServiceResult.Failure(updated.Message);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (OrganizationRules.IsUniqueViolation(exception, "IX_Schools_Email"))
        {
            return ServiceResult.Failure("Email cơ sở đào tạo đã được sử dụng.");
        }
        return ServiceResult.Success("Đã cập nhật thông tin cơ sở đào tạo.");
    }
}
