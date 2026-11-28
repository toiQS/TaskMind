namespace TaskMind.Apps.Models.Admins;

public sealed record AdminWorkflowItem(
    string Id,
    string Title,
    string Category,
    string Description,
    string Status,
    string TimeLabel,
    IReadOnlyList<string> AvailableActions,
    string? LastActionReason = null,
    string? ProtectedDetails = null,
    bool IsProtectedDetailsVisible = false,
    decimal? Amount = null,
    string Currency = "VND",
    string? SourceType = null,
    DateTime? OccurredAtUtc = null,
    string? Group = null)
{
    public bool CanProcess => AvailableActions.Count > 0;
    public bool HasAmount => Amount.HasValue;
    public string AmountLabel => Amount.HasValue
        ? $"{Amount.Value.ToString("N0", System.Globalization.CultureInfo.CurrentCulture)} {Currency}"
        : string.Empty;
    public string LastActionReasonLabel => LastActionReason ?? string.Empty;
    public string ProtectedDetailsLabel => ProtectedDetails ?? string.Empty;
}
