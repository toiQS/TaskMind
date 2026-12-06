using System.Collections.ObjectModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

public static class UserSkillAssessmentStore
{
    public static ObservableCollection<UserSkillAssessmentSubmission> Submissions { get; } = [];
}

