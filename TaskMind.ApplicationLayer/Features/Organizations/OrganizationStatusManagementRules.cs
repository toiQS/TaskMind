using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

internal static partial class OrganizationRules
{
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
