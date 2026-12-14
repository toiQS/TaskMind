using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

internal static class OrganizationRules
{
    /// <summary>Retrieves current account.</summary>
    public static async Task<Account?> GetCurrentAccount(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var id = session.GetUserId();
        if (!id.HasValue || id.Value == Guid.Empty) return null;
        return await db.Accounts.SingleOrDefaultAsync(item => item.Id == id.Value, ct);
    }

    /// <summary>Retrieves current user.</summary>
    public static async Task<User?> GetCurrentUser(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var account = await GetCurrentAccount(db, session, ct);
        return account is User { IsVerified: true } user && user.Status == EntityStatus.Active ? user : null;
    }

    /// <summary>Retrieves system admin.</summary>
    public static async Task<Admin?> GetSystemAdmin(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var account = await GetCurrentAccount(db, session, ct);
        return account is Admin { IsVerified: true } admin && admin.Status == EntityStatus.Active ? admin : null;
    }

    /// <summary>Performs the is system admin operation.</summary>
    public static async Task<bool> IsSystemAdmin(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct) =>
        await GetSystemAdmin(db, session, ct) is not null;

    /// <summary>Performs the is valid email operation.</summary>
    public static bool IsValidEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email) &&
        System.Net.Mail.MailAddress.TryCreate(email, out var parsed) &&
        string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase);

    /// <summary>Performs the is address valid operation.</summary>
    public static bool IsAddressValid(OrganizationAddressDto? address) =>
        address is not null &&
        !string.IsNullOrWhiteSpace(address.Street) &&
        !string.IsNullOrWhiteSpace(address.City) &&
        !string.IsNullOrWhiteSpace(address.Country);

    /// <summary>Performs the is unique violation operation.</summary>
    public static bool IsUniqueViolation(DbUpdateException exception, params string[] constraints) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: not null
        } postgresException && constraints.Contains(postgresException.ConstraintName, StringComparer.Ordinal);

    /// <summary>Performs the to address operation.</summary>
    public static Address ToAddress(OrganizationAddressDto? address) =>
        address is null ? new Address() : new Address(address.Street ?? "", address.City ?? "", address.Country ?? "");

    /// <summary>Attempts to paging.</summary>
    public static bool TryPaging(int page, int pageSize, out int skip)
    {
        skip = 0;
        if (page < 1 || pageSize is < 1 or > 100) return false;
        var offset = ((long)page - 1) * pageSize;
        if (offset > int.MaxValue) return false;
        skip = (int)offset;
        return true;
    }

    /// <summary>Attempts to status.</summary>
    public static bool TryStatus(string? value, out string? status)
    {
        status = null;
        if (string.IsNullOrWhiteSpace(value)) return true;
        if (string.Equals(value, "Pending", StringComparison.OrdinalIgnoreCase))
            status = "Pending";
        else if (string.Equals(value, "Approved", StringComparison.OrdinalIgnoreCase))
            status = "Approved";
        else if (string.Equals(value, "Rejected", StringComparison.OrdinalIgnoreCase))
            status = "Rejected";
        else
            return false;
        return true;
    }

    /// <summary>Performs the add organization record operation.</summary>
    public static ServiceResult AddOrganizationRecord(
        IApplicationDbContext db,
        Guid actorId,
        Guid ownerId,
        Guid entityId,
        string entityType,
        string action,
        string title,
        string message,
        NotificationType notificationType)
    {
        var audit = AuditLog.Record(actorId, action, entityType, entityId);
        if (!audit.IsSuccess || audit.Data is null) return ServiceResult.Error(audit.Message);
        var notification = Notification.Create(
            ownerId,
            title,
            message,
            notificationType);
        if (!notification.IsSuccess || notification.Data is null)
            return ServiceResult.Error(notification.Message);
        db.AuditLogs.Add(audit.Data);
        db.Notifications.Add(notification.Data);
        return ServiceResult.Success();
    }

    /// <summary>Performs the change status operation.</summary>
    public static async Task<ServiceResult> ChangeStatus(
        IApplicationDbContext db,
        ICurrentSessionProvider session,
        Guid entityId,
        bool suspend,
        bool isCompany,
        CancellationToken ct)
    {
        var actor = await GetSystemAdmin(db, session, ct);
        if (actor is null) return ServiceResult.Forbidden();
        var entityType = isCompany ? "Company" : "School";
        var status = suspend ? "tạm ngưng" : "kích hoạt lại";
        if (isCompany)
        {
            var entity = await db.Companies.SingleOrDefaultAsync(item => item.Id == entityId, ct);
            if (entity is null) return ServiceResult.NotFound("Không tìm thấy công ty.");
            var result = suspend ? entity.Suspend() : entity.Reactivate();
            if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
            var recipientId = await db.AdminCompanies.Where(item => item.CompanyId == entity.Id)
                .Select(item => item.Id).FirstOrDefaultAsync(ct);
            if (recipientId == Guid.Empty)
                return ServiceResult.Failure("Không tìm thấy tài khoản quản trị công ty.");
            var records = AddOrganizationRecord(db, actor.Id, recipientId, entity.Id,
                entityType, suspend ? "OrganizationSuspended" : "OrganizationReactivated",
                $"{entityType} đã được {(suspend ? "tạm ngưng" : "kích hoạt lại")}.",
                $"{entityType} {entity.CompanyName} đã được {(suspend ? "tạm ngưng" : "kích hoạt lại")} bởi quản trị viên.",
                suspend ? NotificationType.Warning : NotificationType.Success);
            if (!records.IsSuccess) return records;
        }
        else
        {
            var entity = await db.Schools.SingleOrDefaultAsync(item => item.Id == entityId, ct);
            if (entity is null) return ServiceResult.NotFound("Không tìm thấy cơ sở đào tạo.");
            var result = suspend ? entity.Suspend() : entity.Reactivate();
            if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
            var recipientId = await db.AdminSchools.Where(item => item.SchoolId == entity.Id)
                .Select(item => item.Id).FirstOrDefaultAsync(ct);
            if (recipientId == Guid.Empty)
                return ServiceResult.Failure("Không tìm thấy tài khoản quản trị cơ sở đào tạo.");
            var records = AddOrganizationRecord(db, actor.Id, recipientId, entity.Id,
                entityType, suspend ? "OrganizationSuspended" : "OrganizationReactivated",
                $"{entityType} đã được {(suspend ? "tạm ngưng" : "kích hoạt lại")}.",
                $"{entityType} {entity.SchoolName} đã được {(suspend ? "tạm ngưng" : "kích hoạt lại")} bởi quản trị viên.",
                suspend ? NotificationType.Warning : NotificationType.Success);
            if (!records.IsSuccess) return records;
        }
        await db.SaveChangesAsync(ct);
        return ServiceResult.Success($"Đã {status} {entityType.ToLowerInvariant()}.");
    }

    /// <summary>Performs the change membership operation.</summary>
    public static async Task<ServiceResult> ChangeMembership(
        IApplicationDbContext db,
        ICurrentSessionProvider session,
        Guid entityId,
        string package,
        bool isCompany,
        CancellationToken ct)
    {
        var actor = await GetSystemAdmin(db, session, ct);
        if (actor is null) return ServiceResult.Forbidden();
        if (string.IsNullOrWhiteSpace(package))
            return ServiceResult.Failure("Gói dịch vụ không được để trống.");
        var servicePackage = await db.ServicePackages.SingleOrDefaultAsync(
            item => item.PackageCode == package.Trim(), ct);
        if (servicePackage is null)
            return ServiceResult.NotFound("Không tìm thấy gói dịch vụ.");
        var entityType = isCompany ? "Company" : "School";
        if (isCompany)
        {
            var entity = await db.Companies.SingleOrDefaultAsync(item => item.Id == entityId, ct);
            if (entity is null) return ServiceResult.NotFound("Không tìm thấy công ty.");
            var changed = entity.ChangeMembershipPackage(servicePackage);
            if (!changed.IsSuccess) return ServiceResult.Failure(changed.Message);
            var recipientId = await db.AdminCompanies.Where(item => item.CompanyId == entity.Id)
                .Select(item => item.Id).FirstOrDefaultAsync(ct);
            if (recipientId == Guid.Empty)
                return ServiceResult.Failure("Không tìm thấy tài khoản quản trị công ty.");
            var records = AddOrganizationRecord(db, actor.Id, recipientId, entity.Id,
                entityType, "MembershipPackageChanged", "Gói dịch vụ đã được cập nhật.",
                $"Gói dịch vụ của {entity.CompanyName} đã được cập nhật thành {servicePackage.Name}.",
                NotificationType.System);
            if (!records.IsSuccess) return records;
        }
        else
        {
            var entity = await db.Schools.SingleOrDefaultAsync(item => item.Id == entityId, ct);
            if (entity is null) return ServiceResult.NotFound("Không tìm thấy cơ sở đào tạo.");
            var changed = entity.ChangeMembershipPackage(servicePackage);
            if (!changed.IsSuccess) return ServiceResult.Failure(changed.Message);
            var recipientId = await db.AdminSchools.Where(item => item.SchoolId == entity.Id)
                .Select(item => item.Id).FirstOrDefaultAsync(ct);
            if (recipientId == Guid.Empty)
                return ServiceResult.Failure("Không tìm thấy tài khoản quản trị cơ sở đào tạo.");
            var records = AddOrganizationRecord(db, actor.Id, recipientId, entity.Id,
                entityType, "MembershipPackageChanged", "Gói dịch vụ đã được cập nhật.",
                $"Gói dịch vụ của {entity.SchoolName} đã được cập nhật thành {servicePackage.Name}.",
                NotificationType.System);
            if (!records.IsSuccess) return records;
        }
        await db.SaveChangesAsync(ct);
        return ServiceResult.Success($"Đã cập nhật gói dịch vụ {entityType.ToLowerInvariant()}.");
    }
}
