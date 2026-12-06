using System.Collections.ObjectModel;
using System.ComponentModel;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public static class TeacherAssessmentStore
{
    public static ObservableCollection<TeacherAssessment> AssignedAssessments { get; } = [];
    public static ObservableCollection<TeacherAssessment> BankAssessments { get; } = [];
}

