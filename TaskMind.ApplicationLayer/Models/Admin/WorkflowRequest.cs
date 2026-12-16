namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Workflow proposal or follow-up request for administrators.
/// <para>VI: Đề xuất quy trình hoặc yêu cầu xử lý dành cho quản trị viên.</para>
/// </summary>
public sealed record WorkflowRequest(string Title, string Category, string Description, DateTimeOffset? DueAt);
