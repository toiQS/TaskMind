using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserReviewsViewModel : ViewModelBase
{
    private string _reviewTab = "Sent";
    private UserColleague? _selectedColleague;
    private string _reviewComment = string.Empty;
    private int _reviewScore = 5;

    public UserReviewsViewModel()
    {
        SentReviews =
        [
            new("Trần Quốc Bảo", "Thành viên nhóm", "GreenTech", "Junior Developer",
                "Chủ động hỗ trợ kỹ thuật và hoàn thành nhiệm vụ đúng hạn.", 5, true),
            new("Võ Ngọc Mai", "Thành viên nhóm", "TaskMind Studio", "UI/UX Designer",
                "Có tư duy giao diện tốt và phối hợp rõ ràng.", 4, true)
        ];
        ReceivedReviews =
        [
            new("Cô Minh", "Giảng viên", "Trường Công nghệ TaskMind", "Giảng viên hướng dẫn",
                "Có nền tảng tốt và chủ động tìm hiểu thêm.", 5, false),
            new("Phạm Quốc Bảo", "Quản lý dự án", "GreenTech", "Project Lead",
                "Xử lý dữ liệu cẩn thận và phối hợp hiệu quả.", 5, false)
        ];
        Colleagues =
        [
            new("Trần Quốc Bảo", "Thành viên nhóm", "GreenTech", "Junior Developer"),
            new("Võ Ngọc Mai", "Thành viên nhóm", "TaskMind Studio", "UI/UX Designer"),
            new("Phạm Quốc Bảo", "Quản lý dự án", "GreenTech", "Project Lead")
        ];
        _selectedColleague = Colleagues[0];
        CreateReviewCommand = new RelayCommand(_ => CreateReview(), _ => CanCreateReview);
        SelectTabCommand = new RelayCommand(tab =>
        {
            if (tab is string value)
            {
                _reviewTab = value;
                OnPropertyChanged(nameof(IsSentSelected));
                OnPropertyChanged(nameof(IsReceivedSelected));
            }
        });
    }

    public ObservableCollection<UserReview> SentReviews { get; }
    public ObservableCollection<UserReview> ReceivedReviews { get; }
    public ObservableCollection<UserColleague> Colleagues { get; }
    public RelayCommand SelectTabCommand { get; }
    public RelayCommand CreateReviewCommand { get; }
    public bool IsSentSelected => _reviewTab == "Sent";
    public bool IsReceivedSelected => _reviewTab == "Received";
    private string _createStatus = string.Empty;
    public string CreateStatus
    {
        get => _createStatus;
        private set => SetProperty(ref _createStatus, value);
    }
    public UserColleague? SelectedColleague
    {
        get => _selectedColleague;
        set
        {
            if (SetProperty(ref _selectedColleague, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
    public string ReviewComment
    {
        get => _reviewComment;
        set
        {
            if (SetProperty(ref _reviewComment, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
    public int ReviewScore
    {
        get => _reviewScore;
        set
        {
            if (SetProperty(ref _reviewScore, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
    public IReadOnlyList<int> ReviewScores { get; } = [1, 2, 3, 4, 5];

    private bool CanCreateReview =>
        SelectedColleague is not null &&
        !string.IsNullOrWhiteSpace(ReviewComment) &&
        ReviewScore is >= 1 and <= 5;

    private void CreateReview()
    {
        if (!CanCreateReview || SelectedColleague is not { } colleague)
            return;

        SentReviews.Add(new UserReview(
            colleague.Name,
            colleague.Role,
            colleague.Company,
            colleague.Position,
            ReviewComment.Trim(),
            ReviewScore,
            true));
        ReviewComment = string.Empty;
        CreateStatus = $"Đã tạo đánh giá cho {colleague.Name}.";
        CommandManager.InvalidateRequerySuggested();
    }
}

