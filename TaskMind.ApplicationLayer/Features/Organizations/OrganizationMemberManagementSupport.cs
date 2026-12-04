namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record OrganizationMemberDto(
    Guid AccountId, Guid LinkedUserId, string FirstName, string LastName,
    string NickName, bool IsActive, DateTimeOffset CreatedAtUtc, DateTimeOffset? LeftAtUtc);

public sealed record OrganizationMembersPageDto(
    IReadOnlyCollection<OrganizationMemberDto> Items, int Page, int PageSize, int TotalCount);

public sealed record TransferStudentRequest(Guid TargetSchoolId);
