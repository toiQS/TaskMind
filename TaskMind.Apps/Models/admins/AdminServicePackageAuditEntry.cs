using System.Collections.ObjectModel;
using System.Globalization;

namespace TaskMind.Apps.Models.Admins;

public sealed record AdminServicePackageAuditEntry(
    DateTime OccurredAtUtc,
    string Action,
    string Target,
    string Reason)
{
    public string EntryLabel =>
        $"{OccurredAtUtc.ToLocalTime():dd/MM HH:mm} · {Action} · {Target}: {Reason}";
}

