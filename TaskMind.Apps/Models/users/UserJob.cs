using System.Collections.ObjectModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

public sealed record UserJob(
    string Title,
    string Company,
    string Location,
    string JobType,
    string Industry,
    string ExperienceLevel,
    string Description,
    string Requirements,
    string Contact,
    string Deadline,
    bool IsEligible = true);

