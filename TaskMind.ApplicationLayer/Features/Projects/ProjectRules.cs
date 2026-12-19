using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

internal static partial class ProjectRules
{
    /// <summary>Maps the source entity to its application response model.</summary>
    public static ProjectDto ToDto(Project project) => new(
        project.Id,
        project.Title,
        project.Description,
        project.SourceType.ToString(),
        project.OwningEntityId,
        project.IsExchangeProject,
        project.ProjectStatus.ToString(),
        project.Members.Count(member => member.IsActive),
        project.CreateAt);

    /// <summary>Retrieves active account.</summary>
    public static async Task<Account?> GetActiveAccount(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var id = session.GetUserId();
        if (!id.HasValue || id.Value == Guid.Empty) return null;
        var account = await db.Accounts.SingleOrDefaultAsync(item => item.Id == id.Value, ct);
        return account is { IsVerified: true, Status: EntityStatus.Active } ? account : null;
    }

    /// <summary>Retrieves system admin.</summary>
    public static async Task<Admin?> GetSystemAdmin(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct) =>
        await GetActiveAccount(db, session, ct) is Admin admin ? admin : null;

    public static bool TryEnum<TEnum>(string? value, out TEnum? result) where TEnum : struct, Enum
    {
        result = null;
        if (string.IsNullOrWhiteSpace(value)) return true;
        if (!Enum.TryParse<TEnum>(value.Trim(), true, out var parsed) ||
            !Enum.IsDefined(parsed) ||
            !string.Equals(Enum.GetName(parsed), value.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;
        result = parsed;
        return true;
    }

    /// <summary>Maps the environment keys used by TaskMind.Apps to repository environments.</summary>
    public static bool TryProjectEnvironment(
        string? value, out ProjectEnvironmentType? environment)
    {
        environment = value?.Trim().ToLowerInvariant() switch
        {
            "dev" or "development" => ProjectEnvironmentType.Dev,
            "test" or "testing" => ProjectEnvironmentType.Test,
            "prod" or "product" or "production" => ProjectEnvironmentType.Product,
            _ => null
        };
        return environment.HasValue;
    }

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

    /// <summary>Attempts to member status.</summary>
    public static bool TryMemberStatus(string? value, out string? status)
    {
        status = null;
        if (string.IsNullOrWhiteSpace(value) || value.Equals("All", StringComparison.OrdinalIgnoreCase))
            return true;
        if (value.Equals("Active", StringComparison.OrdinalIgnoreCase)) status = "Active";
        else if (value.Equals("Left", StringComparison.OrdinalIgnoreCase)) status = "Left";
        else return false;
        return true;
    }

    /// <summary>Performs the status message operation.</summary>
    public static string StatusMessage(Project project, ProjectStatus status, string? reason) =>
        $"Trạng thái dự án đã thay đổi thành {status}." +
        (string.IsNullOrWhiteSpace(reason) ? string.Empty : $" Lý do: {reason.Trim()}");
}
