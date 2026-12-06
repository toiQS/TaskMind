using System.Collections.ObjectModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

public sealed record UserReview(
    string PersonName,
    string Role,
    string Company,
    string Position,
    string Comment,
    int Score,
    bool IsSent);

