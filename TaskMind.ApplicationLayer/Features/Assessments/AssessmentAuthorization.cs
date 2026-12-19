using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

internal static class AssessmentAuthorization
{
    /// <summary>Checks whether the account may manage the active company or school owner.</summary>
    public static async Task<bool> CanManageOwnerAsync(
        IApplicationDbContext dbContext,
        AssessmentAccount assessmentAccount,
        TestOwnerType ownerType,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        if (ownerType == TestOwnerType.Platform)
            return assessmentAccount.Account is Admin &&
                   await IsOwnerActiveAsync(dbContext, ownerType, ownerId, cancellationToken);

        if (assessmentAccount.Account.Role == AccountRole.Admin)
            return await IsOwnerActiveAsync(dbContext, ownerType, ownerId, cancellationToken);

        if (!await IsOwnerActiveAsync(dbContext, ownerType, ownerId, cancellationToken))
            return false;

        return (ownerType, assessmentAccount.Account) switch
        {
            (TestOwnerType.Company, AdminCompany admin) => admin.CompanyId == ownerId,
            (TestOwnerType.School, AdminSchool admin) => admin.SchoolId == ownerId,
            (TestOwnerType.School, Teacher teacher) =>
                teacher.IsActive && teacher.SchoolId == ownerId,
            _ => false
        };
    }

    /// <summary>Checks that the company or school owner exists and is active.</summary>
    public static async Task<bool> IsOwnerActiveAsync(
        IApplicationDbContext dbContext,
        TestOwnerType ownerType,
        Guid ownerId,
        CancellationToken cancellationToken) =>
        ownerType switch
        {
            TestOwnerType.Company => await dbContext.Companies.AnyAsync(
                company => company.Id == ownerId &&
                           company.IsVerified &&
                           company.Status == EntityStatus.Active,
                cancellationToken),
            TestOwnerType.School => await dbContext.Schools.AnyAsync(
                school => school.Id == ownerId &&
                          school.IsVerified &&
                          school.Status == EntityStatus.Active,
                cancellationToken),
            TestOwnerType.Platform => await dbContext.Admins.AnyAsync(
                admin => admin.Id == ownerId &&
                         admin.IsVerified &&
                         admin.Status == EntityStatus.Active,
                cancellationToken),
            _ => false
        };
}
