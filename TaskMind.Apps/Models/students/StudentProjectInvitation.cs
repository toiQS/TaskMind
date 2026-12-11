namespace TaskMind.Apps.Models.Students;

public sealed record StudentProjectInvitation(
    string StudentCode,
    string StudentName,
    string Email,
    DateTime SentAt,
    string Status = "Pending");
