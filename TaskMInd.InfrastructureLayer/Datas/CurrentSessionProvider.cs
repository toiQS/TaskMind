using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using TaskMind.ApplicationLayers.Commons;

namespace TaskMInd.InfrastructureLayer.Datas;

/// <summary>Compatibility alias for the shared workspace claim names.</summary>
public static class WorkspaceClaimTypes
{
    public const string Kind = TaskMind.ApplicationLayers.Commons.WorkspaceClaimTypes.Kind;
    public const string OrganizationId = TaskMind.ApplicationLayers.Commons.WorkspaceClaimTypes.OrganizationId;
}

public class CurrentSessionProvider : ICurrentSessionProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentSessionProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal =>
        _httpContextAccessor.HttpContext?.User is { Identity.IsAuthenticated: true } user ? user : null;

    public Guid? GetUserId()
    {
        var value = Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? Principal?.FindFirst("sub")?.Value;
        return Guid.TryParse(value, out var accountId) ? accountId : null;
    }

    public LoginWorkspace? GetWorkspace()
    {
        if (GetUserId() is null ||
            !Enum.TryParse<WorkspaceKind>(Principal?.FindFirst(WorkspaceClaimTypes.Kind)?.Value, true, out var kind) ||
            !Enum.IsDefined(kind))
            return null;

        if (kind is WorkspaceKind.Admin or WorkspaceKind.Personal)
            return new LoginWorkspace(kind);

        // Company và School bắt buộc phải có Id tổ chức.
        return Guid.TryParse(Principal?.FindFirst(WorkspaceClaimTypes.OrganizationId)?.Value, out var organizationId)
            ? new LoginWorkspace(kind, organizationId)
            : null;
    }
}
