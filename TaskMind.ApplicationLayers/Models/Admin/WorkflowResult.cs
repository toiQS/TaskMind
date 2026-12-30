namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Workflow item and current owner/state shown in the administration workspace.
/// <para>VI: Mục quy trình cùng người phụ trách và trạng thái hiện tại trong không gian quản
///     trị.</para>
/// </summary>
public sealed record WorkflowResult(Guid Id, string Title, string Category, string Status, DateTimeOffset? DueAt);
