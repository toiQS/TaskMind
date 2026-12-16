using System.Collections.ObjectModel;
using System.Collections.Specialized;
using TaskMind.Apps.Models.Students;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public sealed class TeacherProjectTeam : ViewModelBase
{
    private TeacherProjectTeamStatus _status;
    private string _reviewNote;
    private StudentProject? _project;

    public TeacherProjectTeam(
        Guid id,
        string leaderCode,
        string leaderName,
        IEnumerable<TeacherProjectMember> members,
        string submittedAt)
    {
        Id = id;
        LeaderCode = leaderCode;
        LeaderName = leaderName;
        Members = new ObservableCollection<TeacherProjectMember>(members);
        Members.CollectionChanged += OnMembersCollectionChanged;
        SubmittedAt = submittedAt;
        _status = TeacherProjectTeamStatus.Pending;
        _reviewNote = string.Empty;
    }

    public Guid Id { get; }
    public string LeaderCode { get; }
    public string LeaderName { get; }
    public ObservableCollection<TeacherProjectMember> Members { get; }
    public StudentProject? Project
    {
        get => _project;
        set
        {
            if (SetProperty(ref _project, value))
                SyncProjectMembers();
        }
    }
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
                OnPropertyChanged(nameof(IsApproved));
            }
        }
    }
    public string ReviewNote { get => _reviewNote; set => SetProperty(ref _reviewNote, value); }
    public bool IsPending => Status == TeacherProjectTeamStatus.Pending;
    public bool IsApproved => Status == TeacherProjectTeamStatus.Approved;
    public string StatusLabel => Status switch
    {
        TeacherProjectTeamStatus.Pending => "Chờ giảng viên duyệt",
        TeacherProjectTeamStatus.Approved => "Đã duyệt",
        TeacherProjectTeamStatus.Rejected => "Cần chỉnh sửa",
        _ => throw new ArgumentOutOfRangeException(nameof(Status), Status, "Trạng thái nhóm không hợp lệ.")
    };

    private void OnMembersCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args) =>
        SyncProjectMembers();

    private void SyncProjectMembers()
    {
        if (Project is null)
            return;

        Project.UpdateMembers(Members.Select(member =>
        {
            var parts = member.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var initials = parts.Length switch
            {
                0 => "HV",
                1 => parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant(),
                _ => $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant()
            };
            return new StudentProjectMember(
                member.Name,
                member.IsLeader ? "Trưởng nhóm" : "Thành viên",
                initials);
        }));
    }
}

