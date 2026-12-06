using System.Collections.ObjectModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

public sealed record UserExperience(
    string Title,
    string Organization,
    string Role,
    string StartDate,
    string EndDate,
    string Description,
    bool IsEducation);

