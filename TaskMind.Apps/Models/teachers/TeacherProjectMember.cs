using System.Collections.ObjectModel;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public sealed record TeacherProjectMember(string StudentCode, string Name, bool IsLeader);

