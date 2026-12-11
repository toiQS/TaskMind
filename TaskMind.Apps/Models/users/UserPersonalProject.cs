namespace TaskMind.Apps.Models.Users;

public sealed record UserPersonalProject(
    Guid Id,
    string Title,
    string Description,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    bool IsDeleted = false,
    DateTimeOffset? DeletedAt = null)
{
    public string DisplayStatus => IsDeleted ? "Đã xóa mềm" : Status;
    public string? SourceStorageRoot { get; init; }
}
