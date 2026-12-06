using System.Collections.ObjectModel;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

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

