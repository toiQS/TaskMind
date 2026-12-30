namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Audit event returned when an administrator reviews changes or protected conversations.
/// <para>VI: Sự kiện kiểm toán trả về khi quản trị viên xem xét thay đổi hoặc hội thoại được
///     bảo vệ.</para>
/// </summary>
public sealed record AuditLogResult(Guid Id, string Actor, string Action, string Resource, DateTimeOffset OccurredAt);
