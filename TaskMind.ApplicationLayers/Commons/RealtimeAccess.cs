using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Commons;

/// <summary>Quyền theo dõi thay đổi. Loại không khai báo ở đây thì bị từ chối.</summary>
public sealed class RealtimeAccess(IApplicationDbContext db)
{
    public async Task<bool> CanWatchAsync(Guid userId, string type, Guid id, CancellationToken ct)
    {
        if (!await db.Accounts.AnyAsync(a => a.Id == userId && a.Status == EntityStatus.Active, ct))
            return false;

        var isAdmin = await db.Admins.AnyAsync(a => a.Id == userId, ct);

        return type switch
        {
            "Chat" => await db.ChatMembers.AnyAsync(m =>
                m.ChatId == id && m.AccountId == userId && m.LeftAtUtc == null, ct),

            "Project" =>
                await db.PersonalProjects.AnyAsync(p => p.ProjectId == id && p.Members.Any(m =>
                    m.UserId == userId && m.JoinedAtUtc != null && m.LeftAtUtc == null), ct) ||
                await db.CompanyProjects.AnyAsync(p => p.ProjectId == id && p.Members.Any(m =>
                    m.LeftAt == null && m.CompanyMember.UserId == userId &&
                    m.CompanyMember.Status == EntityStatus.Active), ct),

            "JobPosting" => await db.JobPostings.AnyAsync(j => j.Id == id && db.CompanyMembers.Any(m =>
                m.CompanyId == j.CompanyId && m.UserId == userId && m.Status == EntityStatus.Active), ct),

            "TestPaper" => await db.TestPapers.AnyAsync(t =>
                t.Id == id && (isAdmin || t.AuthorId == userId), ct),

            "Contract" => await CanWatchContractAsync(userId, id, isAdmin, ct),

            _ => false
        };
    }

    private async Task<bool> CanWatchContractAsync(Guid userId, Guid id, bool isAdmin, CancellationToken ct)
    {
        var owned = db.CompanyMembers
            .Where(m => m.UserId == userId && m.Type == CompanyType.Owner && m.Status == EntityStatus.Active)
            .Select(m => m.CompanyId);
        var schools = db.SchoolMembers
            .Where(m => m.UserId == userId && m.Role == SchoolRole.Admin && m.Status == EntityStatus.Active)
            .Select(m => m.SchoolId);

        return
            await db.LaborContracts.AnyAsync(c => c.Id == id &&
                (c.UserId == userId || owned.Contains(c.CompanyId)), ct) ||
            await db.EconomicContracts.AnyAsync(c => c.Id == id &&
                (owned.Contains(c.CompanyAId) || owned.Contains(c.CompanyBId)), ct) ||
            await db.CooperationContracts.AnyAsync(c => c.Id == id &&
                (owned.Contains(c.CompanyAId) || owned.Contains(c.CompanyBId)), ct) ||
            await db.PartnershipContracts.AnyAsync(c => c.Id == id &&
                (owned.Contains(c.CompanyId) || schools.Contains(c.SchoolId)), ct) ||
            await db.PlatformContracts.AnyAsync(c => c.Id == id &&
                (isAdmin || owned.Contains(c.CompanyId)), ct);
    }
}