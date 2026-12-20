using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserReviewsViewModel : ViewModelBase
{
    private string _reviewTab = "Sent";
    private UserColleague? _selectedColleague;
    private string _reviewComment = string.Empty;
    private int _reviewScore = 5;
    private string _dataNotice = "Đang tải đánh giá từ API...";

    public UserReviewsViewModel()
    {
        SentReviews = [];
        ReceivedReviews = [];
        Colleagues = [];
        _ = LoadAsync();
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
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }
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
        CreateStatus = "API tạo đánh giá yêu cầu SubjectId; màn hình chưa cung cấp mã người nhận.";
    }

    private async Task LoadAsync()
    {
        try
        {
            var profile = await ApiServices.Shared.GetAsync<ProfileResponse>("me/profile");
            if (!profile.Succeeded || profile.Data is null)
            {
                DataNotice = profile.Message;
                return;
            }

            var response = await ApiServices.Shared.GetAsync<ReviewPage>(
                $"users/{profile.Data.UserId:D}/reviews");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            ReceivedReviews.Clear();
            foreach (var review in response.Data.Items)
                ReceivedReviews.Add(new(review.Author, "", "", "", review.Comment, review.Rating, false));
            DataNotice = "Đánh giá về tài khoản được tải từ API. API không có endpoint liệt kê đánh giá đã viết hoặc người nhận có thể đánh giá.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải đánh giá đã hết thời gian chờ.";
        }
    }

    public sealed record ProfileResponse(Guid UserId);
    public sealed record ReviewPage(IReadOnlyList<ReviewResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record ReviewResponse(
        Guid Id, string Author, int Rating, string Comment, DateTimeOffset CreatedAt);
}

