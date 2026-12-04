using System.Collections.ObjectModel;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public static class TeacherProjectTopicStore
{
    public static ObservableCollection<TeacherProjectTopic> Topics { get; } = [];
}

public sealed class TeacherProjectTopic : ViewModelBase
{
    private string _title;
    private string _description;
    private string _dueDate;
    private int _maxTeamSize;
    private bool _isOpen;

    public TeacherProjectTopic(
        string id,
        string title,
        string description,
        string className,
        string teacherName,
        int maxTeamSize,
        string dueDate)
    {
        Id = id;
        _title = title;
        _description = description;
        ClassName = className;
        TeacherName = teacherName;
        _maxTeamSize = maxTeamSize;
        _dueDate = dueDate;
        _isOpen = true;
        Teams = [];
        Teams.CollectionChanged += (_, args) =>
        {
            OnPropertyChanged(nameof(PendingTeamCount));
            OnPropertyChanged(nameof(TeamCount));
            OnPropertyChanged(nameof(HasTeams));
            OnPropertyChanged(nameof(HasNoTeams));
            if (args.NewItems is not null)
            {
                foreach (TeacherProjectTeam team in args.NewItems)
                    team.PropertyChanged += OnTeamPropertyChanged;
            }
            if (args.OldItems is not null)
            {
                foreach (TeacherProjectTeam team in args.OldItems)
                    team.PropertyChanged -= OnTeamPropertyChanged;
            }
        };
    }

    public string Id { get; }
    public string Title { get => _title; set => SetProperty(ref _title, value); }
    public string Description { get => _description; set => SetProperty(ref _description, value); }
    public string ClassName { get; }
    public string TeacherName { get; }
    public int MaxTeamSize { get => _maxTeamSize; set => SetProperty(ref _maxTeamSize, value); }
    public string DueDate { get => _dueDate; set => SetProperty(ref _dueDate, value); }
    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (SetProperty(ref _isOpen, value))
            {
                OnPropertyChanged(nameof(StatusLabel));
                OnPropertyChanged(nameof(IsClosed));
            }
        }
    }
    public bool IsClosed => !IsOpen;
    public string StatusLabel => IsOpen ? "Đang nhận nhóm" : "Đã đóng";
    public ObservableCollection<TeacherProjectTeam> Teams { get; }
    public int TeamCount => Teams.Count;
    public bool HasTeams => Teams.Count > 0;
    public bool HasNoTeams => !HasTeams;
    public int PendingTeamCount => Teams.Count(team => team.Status == TeacherProjectTeamStatus.Pending);

    private void OnTeamPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(TeacherProjectTeam.Status))
            OnPropertyChanged(nameof(PendingTeamCount));
    }
}

public sealed class TeacherProjectTeam : ViewModelBase
{
    private TeacherProjectTeamStatus _status;
    private string _reviewNote;

    public TeacherProjectTeam(
        string id,
        string leaderCode,
        string leaderName,
        IEnumerable<TeacherProjectMember> members,
        string submittedAt)
    {
        Id = id;
        LeaderCode = leaderCode;
        LeaderName = leaderName;
        Members = new ObservableCollection<TeacherProjectMember>(members);
        SubmittedAt = submittedAt;
        _status = TeacherProjectTeamStatus.Pending;
        _reviewNote = string.Empty;
    }

    public string Id { get; }
    public string LeaderCode { get; }
    public string LeaderName { get; }
    public ObservableCollection<TeacherProjectMember> Members { get; }
    public string SubmittedAt { get; }
    public TeacherProjectTeamStatus Status
    {
        get => _status;
        set
        {
            if (SetProperty(ref _status, value))
            {
                OnPropertyChanged(nameof(StatusLabel));
                OnPropertyChanged(nameof(IsPending));
            }
        }
    }
    public string ReviewNote { get => _reviewNote; set => SetProperty(ref _reviewNote, value); }
    public bool IsPending => Status == TeacherProjectTeamStatus.Pending;
    public string StatusLabel => Status switch
    {
        TeacherProjectTeamStatus.Pending => "Chờ giảng viên duyệt",
        TeacherProjectTeamStatus.Approved => "Đã duyệt",
        TeacherProjectTeamStatus.Rejected => "Cần chỉnh sửa",
        _ => throw new ArgumentOutOfRangeException(nameof(Status), Status, "Trạng thái nhóm không hợp lệ.")
    };
}

public sealed record TeacherProjectMember(string StudentCode, string Name, bool IsLeader);

public enum TeacherProjectTeamStatus
{
    Pending,
    Approved,
    Rejected
}
