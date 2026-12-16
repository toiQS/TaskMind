namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>
///     Target school organization for a student transfer.
/// <para>VI: Trường học đích trong yêu cầu chuyển trường của học viên.</para>
/// </summary>
public sealed record StudentTransferRequest(Guid TargetSchoolId);
