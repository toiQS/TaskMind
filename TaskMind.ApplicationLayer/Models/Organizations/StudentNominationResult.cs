namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>
///     Student nomination details and its current review status.
/// <para>VI: Thông tin đề cử học viên và trạng thái xem xét hiện tại.</para>
/// </summary>
public sealed record StudentNominationResult(Guid Id, Guid StudentId, string StudentName, Guid? CompanyId, string? CompanyName, string Status, string Message, DateTimeOffset CreatedAt);
