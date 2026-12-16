namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Decision and reason used to moderate a submitted record.
/// <para>VI: Quyết định và lý do dùng để kiểm duyệt hồ sơ đã gửi.</para>
/// </summary>
public sealed record ModerationDecisionRequest(string Decision, string Reason);
