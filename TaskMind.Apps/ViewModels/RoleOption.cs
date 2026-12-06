using System.Collections.ObjectModel;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels;

public sealed record RoleOption(
    string Value,
    string Title,
    string Description,
    string Symbol);

