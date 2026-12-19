namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Carries organization member data returned by application operations.</summary>
public sealed record OrganizationMemberDto(
    Guid AccountId, Guid LinkedUserId, string FirstName, string LastName,
    string NickName, string Email, bool IsActive, DateTimeOffset CreatedAtUtc, DateTimeOffset? LeftAtUtc,
    bool CanManageRecruitment = false, string? DepartmentRole = null);

/// <summary>Represents a paginated result containing organization members records.</summary>
public sealed record OrganizationMembersPageDto(
    IReadOnlyCollection<OrganizationMemberDto> Items, int Page, int PageSize, int TotalCount);

/// <summary>Carries the fields required to transfer a student between schools.</summary>
public sealed record TransferStudentRequest(Guid TargetSchoolId);
