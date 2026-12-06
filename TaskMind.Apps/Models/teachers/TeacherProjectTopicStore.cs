using System.Collections.ObjectModel;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public static class TeacherProjectTopicStore
{
    public static ObservableCollection<TeacherProjectTopic> Topics { get; } = [];
}

