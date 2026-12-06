using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed record UserIndependentSkillRequest(
    Guid RequestId,
    string SkillName,
    string RequestType,
    string Status,
    string Detail,
    string SubmittedAt,
    int TargetLevel);

