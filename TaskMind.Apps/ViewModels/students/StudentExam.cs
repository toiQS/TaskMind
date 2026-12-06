using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentExam(
    string title,
    string courseName,
    string dueAt,
    int durationMinutes,
    IEnumerable<StudentExamQuestion> questions)
{
    public string Title { get; } = title;
    public string CourseName { get; } = courseName;
    public string DueAt { get; } = dueAt;
    public int DurationMinutes { get; } = durationMinutes;
    public ObservableCollection<StudentExamQuestion> Questions { get; } = new(questions);
    public string Status { get; set; } = "Chưa làm";
    public string? CodeFilePath { get; set; }
}

