using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed record UpdateAdminAccountCommand(Guid AccountId, AdminAccountUpdateRequest Request)
    : IRequest<ServiceResult<AdminAccountResult>>;

public sealed class UpdateAdminAccountHandler
    : IRequestHandler<UpdateAdminAccountCommand, ServiceResult<AdminAccountResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public UpdateAdminAccountHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<AdminAccountResult>> Handle(
        UpdateAdminAccountCommand command, CancellationToken ct)
    {
        var admin = await OrganizationRules.GetSystemAdmin(_db, _session, ct);
        if (admin is null) return ServiceResult<AdminAccountResult>.Forbidden();
        if (command.AccountId == admin.Id)
            return ServiceResult<AdminAccountResult>.Failure("Không thể tự thay đổi trạng thái tài khoản quản trị hiện tại.");
        if (command.Request is null || string.IsNullOrWhiteSpace(command.Request.Reason) ||
            command.Request.Reason.Trim().Length > 500)
            return ServiceResult<AdminAccountResult>.Failure("Lý do quản trị là bắt buộc và không được vượt quá 500 ký tự.");
        if (!Enum.TryParse<EntityStatus>(command.Request.Status, true, out var status) ||
            !Enum.IsDefined(status))
            return ServiceResult<AdminAccountResult>.Failure("Status chỉ nhận Active, Paused, Blocked hoặc Deleted.");

        var account = await _db.Accounts.SingleOrDefaultAsync(item => item.Id == command.AccountId, ct);
        if (account is null) return ServiceResult<AdminAccountResult>.NotFound("Không tìm thấy tài khoản.");
        if (command.Request.Roles is { Count: > 0 } roles &&
            (roles.Count != 1 || !string.Equals(roles[0], account.Role.ToString(), StringComparison.OrdinalIgnoreCase)))
            return ServiceResult<AdminAccountResult>.Failure("Thay đổi vai trò tài khoản chưa được hỗ trợ.");
        if (account is Admin && status != EntityStatus.Active &&
            await _db.Admins.CountAsync(item => item.Status == EntityStatus.Active && item.IsVerified, ct) <= 1)
            return ServiceResult<AdminAccountResult>.Failure("Không thể vô hiệu hóa quản trị viên hệ thống cuối cùng.");

        account.UpdateStatus(status);
        var safeReason = new string(command.Request.Reason.Trim()
            .Where(character => !char.IsControl(character)).ToArray());
        var audit = AuditLog.Record(admin.Id, $"AccountStatus:{status}: {safeReason}", "Account", account.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<AdminAccountResult>.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);

        var accountWithProfileTask = account.Role switch
        {
            AccountRole.Admin => LoadAccount(_db.Admins, account.Id, ct),
            AccountRole.AdminCompany => LoadAccount(_db.AdminCompanies, account.Id, ct),
            AccountRole.AdminSchool => LoadAccount(_db.AdminSchools, account.Id, ct),
            AccountRole.Staff => LoadAccount(_db.Staffs, account.Id, ct),
            AccountRole.Teacher => LoadAccount(_db.Teachers, account.Id, ct),
            AccountRole.Student => LoadAccount(_db.Students, account.Id, ct),
            AccountRole.User => LoadAccount(_db.Users, account.Id, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(account.Role), account.Role, "Vai trò tài khoản không hợp lệ.")
        };
        var accountWithProfile = await accountWithProfileTask;
        if (accountWithProfile is null)
            return ServiceResult<AdminAccountResult>.Error("Không thể tải lại hồ sơ tài khoản sau khi cập nhật.");

        return ServiceResult<AdminAccountResult>.Success(new AdminAccountResult(
            accountWithProfile.Id,
            accountWithProfile.Profile.Email,
            $"{accountWithProfile.Profile.FirstName} {accountWithProfile.Profile.LastName}".Trim(),
            accountWithProfile.Role.ToString(),
            accountWithProfile.Status.ToString()));
    }

    private static async Task<Account?> LoadAccount<TAccount>(
        DbSet<TAccount> accounts, Guid accountId, CancellationToken ct)
        where TAccount : Account =>
        await accounts.AsNoTracking().Include(item => item.Profile)
            .SingleOrDefaultAsync(item => item.Id == accountId, ct);
}
