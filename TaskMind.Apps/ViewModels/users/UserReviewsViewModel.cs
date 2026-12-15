using System.Net.Http;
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
    private readonly UserApiService _api = UserApiService.Shared;
    private readonly Dictionary<UserColleague, Guid> _companyIds = [];
    private Guid _accountId;
    private bool _isCreating;

    public UserReviewsViewModel()
    {
        SentReviews = [];
        ReceivedReviews = [];
        Colleagues = [];
        CreateReviewCommand = new AsyncRelayCommand(CreateReviewAsync, () => CanCreateReview);
        SelectTabCommand = new RelayCommand(tab =>
        {
            if (tab is string value)
            {
                _reviewTab = value;
                OnPropertyChanged(nameof(IsSentSelected));
                OnPropertyChanged(nameof(IsReceivedSelected));
            }
        });
        _ = LoadAsync();
    }

    public ObservableCollection<UserReview> SentReviews { get; }
    public ObservableCollection<UserReview> ReceivedReviews { get; }
    public ObservableCollection<UserColleague> Colleagues { get; }
    public RelayCommand SelectTabCommand { get; }
    public AsyncRelayCommand CreateReviewCommand { get; }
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
        _companyIds.ContainsKey(SelectedColleague) &&
        !string.IsNullOrWhiteSpace(ReviewComment) &&
        ReviewScore is >= 1 and <= 5 &&
        !_isCreating;

    private async Task LoadAsync()
    {
        CreateStatus = "Đang tải đánh giá và doanh nghiệp bạn có thể đánh giá...";
        try
        {
            var profile = await _api.GetMyProfileAsync();
            _accountId = profile.AccountId;
            var received = await _api.GetUserReviewsAsync(_accountId);
            ReceivedReviews.Clear();
            foreach (var review in received)
            {
                ReceivedReviews.Add(new(
                    review.ReviewerName,
                    "Người đánh giá",
                    string.Empty,
                    string.Empty,
                    review.Comment,
                    review.Rating,
                    false));
            }

            var applications = await _api.GetMyJobApplicationsAsync();
            var eligibleCompanies = applications
                .Where(application => string.Equals(application.Status, "Accepted", StringComparison.OrdinalIgnoreCase))
                .GroupBy(application => application.CompanyId)
                .Select(group => group.First())
                .ToArray();

            Colleagues.Clear();
            _companyIds.Clear();
            SentReviews.Clear();
            foreach (var application in eligibleCompanies)
            {
                var colleague = new UserColleague(
                    application.CompanyName,
                    "Nhà tuyển dụng",
                    application.CompanyName,
                    application.JobTitle);
                Colleagues.Add(colleague);
                _companyIds[colleague] = application.CompanyId;
                var reviews = await _api.GetCompanyReviewsAsync(application.CompanyId);
                foreach (var review in reviews.Where(item => item.ReviewerAccountId == _accountId))
                {
                    SentReviews.Add(new(
                        application.CompanyName,
                        "Đánh giá công ty",
                        application.CompanyName,
                        application.JobTitle,
                        review.Comment,
                        review.Rating,
                        true));
                }
            }

            SelectedColleague = Colleagues.FirstOrDefault();
            CreateStatus = Colleagues.Count == 0
                ? "Bạn có thể đánh giá công ty sau khi hồ sơ ứng tuyển được chấp nhận."
                : string.Empty;
        }
        catch (TaskMindApiException exception)
        {
            CreateStatus = $"Không thể tải đánh giá: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            CreateStatus = $"Không thể kết nối để tải đánh giá: {exception.Message}";
        }
    }

    private async Task CreateReviewAsync()
    {
        if (!CanCreateReview || SelectedColleague is not { } colleague ||
            !_companyIds.TryGetValue(colleague, out var companyId))
            return;

        _isCreating = true;
        CommandManager.InvalidateRequerySuggested();
        try
        {
            await _api.CreateReviewAsync("Company", companyId, ReviewScore, ReviewComment.Trim());
            SentReviews.Add(new UserReview(
                colleague.Name,
                "Đánh giá công ty",
                colleague.Company,
                colleague.Position,
                ReviewComment.Trim(),
                ReviewScore,
                true));
            ReviewComment = string.Empty;
            CreateStatus = $"Đã gửi đánh giá cho {colleague.Name}.";
        }
        catch (TaskMindApiException exception)
        {
            CreateStatus = $"Không thể gửi đánh giá: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            CreateStatus = $"Không thể kết nối để gửi đánh giá: {exception.Message}";
        }
        finally
        {
            _isCreating = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }
}

