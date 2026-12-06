using System.Collections.ObjectModel;
using System.ComponentModel;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public sealed class TeacherSkillReview : ViewModelBase
{
    private string _status;

    public TeacherSkillReview(
        string studentName,
        string skill,
        string currentLevel,
        string requestedLevel,
        string context,
        string requestedAt,
        string status)
    {
        StudentName = studentName;
        Skill = skill;
        CurrentLevel = currentLevel;
        RequestedLevel = requestedLevel;
        Context = context;
        RequestedAt = requestedAt;
        _status = status;
    }

    public string StudentName { get; }
    public string Skill { get; }
    public string CurrentLevel { get; }
    public string RequestedLevel { get; }
    public string Context { get; }
    public string RequestedAt { get; }
    public string Status { get => _status; set => SetProperty(ref _status, value); }
    public bool IsPending => Status == "Đang chờ";
}

