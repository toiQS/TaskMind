using System.Collections.ObjectModel;
using System.ComponentModel;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public sealed class TeacherAssessmentSubmission : ViewModelBase
{
    private decimal? _score;
    private string _status;

    public TeacherAssessmentSubmission(
        string studentName,
        string submittedAt,
        decimal? score,
        string status,
        IEnumerable<TeacherSubmissionAnswer> answers,
        string studentCode = "")
    {
        StudentName = studentName;
        StudentCode = studentCode;
        SubmittedAt = submittedAt;
        _score = score;
        _status = status;
        Answers = answers.ToArray();
    }

    public string StudentName { get; }
    public string StudentCode { get; }
    public string SubmittedAt { get; }
    public decimal? Score
    {
        get => _score;
        set
        {
            if (SetProperty(ref _score, value))
            {
                OnPropertyChanged(nameof(ScoreLabel));
                OnPropertyChanged(nameof(IsGraded));
            }
        }
    }

    public string ScoreLabel => Score?.ToString("0.##") ?? "Chưa có điểm";
    public string Status
    {
        get => _status;
        set
        {
            SetProperty(ref _status, value);
        }
    }
    public bool IsGraded => Score.HasValue;
    public IReadOnlyList<TeacherSubmissionAnswer> Answers { get; }
}

