using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

internal sealed record CompanyAppointmentScope(
    Guid ActorId,
    IReadOnlyCollection<ScheduleEntryCategory> Categories);

internal static class CompanyAppointmentRules
{
    public static async Task<CompanyAppointmentScope?> GetScope(
        IApplicationDbContext db,
        ICurrentSessionProvider session,
        Guid companyId,
        CancellationToken ct)
    {
        if (!await db.Companies.AnyAsync(item =>
                item.Id == companyId &&
                item.IsVerified &&
                item.Status == EntityStatus.Active, ct))
            return null;

        var actor = await OrganizationRules.GetCurrentAccount(db, session, ct);
        if (actor is not { IsVerified: true, Status: EntityStatus.Active })
            return null;

        if (actor is Admin)
            return new CompanyAppointmentScope(actor.Id,
                [ScheduleEntryCategory.Appointment, ScheduleEntryCategory.Interview, ScheduleEntryCategory.Project]);

        if (actor is AdminCompany adminCompany &&
            adminCompany.CompanyId == companyId)
            return new CompanyAppointmentScope(actor.Id,
                [ScheduleEntryCategory.Appointment, ScheduleEntryCategory.Interview, ScheduleEntryCategory.Project]);

        if (actor is not Staff staff ||
            !staff.IsActive ||
            staff.CompanyId != companyId)
            return null;

        return staff.DepartmentRole switch
        {
            StaffDepartmentRole.ProjectManagement =>
                new CompanyAppointmentScope(
                    staff.Id, [ScheduleEntryCategory.Appointment, ScheduleEntryCategory.Project]),
            StaffDepartmentRole.HumanResources =>
                new CompanyAppointmentScope(staff.Id, [ScheduleEntryCategory.Interview]),
            _ => null
        };
    }
}
