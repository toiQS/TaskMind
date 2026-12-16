using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the company updates workflow.</summary>
public sealed class UpdateCompanyHandler : IRequestHandler<UpdateCompanyCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public UpdateCompanyHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to update a company.</summary>
    public async Task<ServiceResult> Handle(UpdateCompanyCommand command, CancellationToken ct)
    {
        var account = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (account is not AdminCompany admin ||
            admin.CompanyId != command.CompanyId ||
            !admin.IsVerified ||
            admin.Status != EntityStatus.Active)
            return ServiceResult.Forbidden("Tài khoản không có quyền cập nhật thông tin công ty.");
        var company = await _db.Companies.SingleOrDefaultAsync(item => item.Id == command.CompanyId, ct);
        if (company is null) return ServiceResult.NotFound("Không tìm thấy công ty.");
        if (admin.LinkedUserId != company.RequestedByUserId)
            return ServiceResult.Forbidden(
                "Chỉ quản trị viên được cấp cho người khởi tạo đăng ký công ty mới có thể cập nhật thông tin.");
        var email = command.Request.Email?.Trim().ToLowerInvariant();
        if (!OrganizationRules.IsValidEmail(email))
            return ServiceResult.Failure("Email công ty không hợp lệ.");
        if (string.IsNullOrWhiteSpace(command.Request.Field) ||
            string.IsNullOrWhiteSpace(command.Request.Phone) ||
            !OrganizationRules.IsAddressValid(command.Request.Address))
            return ServiceResult.Failure("Lĩnh vực, số điện thoại và địa chỉ công ty là bắt buộc.");
        if (await _db.Companies.AnyAsync(item => item.Id != company.Id && item.Email.ToUpper() == email!.ToUpper(), ct))
            return ServiceResult.Failure("Email công ty đã được sử dụng.");
        var updated = company.UpdateDetails(command.Request.Name, command.Request.Field, email!,
            command.Request.Phone, OrganizationRules.ToAddress(command.Request.Address));
        if (!updated.IsSuccess) return ServiceResult.Failure(updated.Message);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (OrganizationRules.IsUniqueViolation(exception, "IX_Companies_Email"))
        {
            return ServiceResult.Failure("Email công ty đã được sử dụng.");
        }
        return ServiceResult.Success("Đã cập nhật thông tin công ty.");
    }
}
