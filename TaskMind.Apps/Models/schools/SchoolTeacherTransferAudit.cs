using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Schools;

public sealed record SchoolTeacherTransferAudit(
    string TeacherName,
    string FromSubject,
    string ToSubject,
    string Reason,
    string TransferredAt);

