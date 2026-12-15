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

public sealed class UserJobsViewModel : ViewModelBase
{
    private string _searchText = string.Empty;
    private string _jobType = "Tất cả hình thức";
    private string _location = "Tất cả địa điểm";
    private string _selectedIndustry = "Tất cả ngành nghề";
    private string _experienceLevel = "Tất cả kinh nghiệm";
    private UserJob? _selectedJob;
    private ICollectionView _jobsView = null!;
    private readonly UserApiService _api = UserApiService.Shared;
    private readonly Dictionary<UserJob, Guid> _jobIds = [];
    private readonly HashSet<Guid> _appliedJobIds = [];
    private string _loadStatus = "Đang tải tin tuyển dụng...";
    private bool _isApplying;

    public UserJobsViewModel()
    {
        Jobs = [];
        _jobsView = CollectionViewSource.GetDefaultView(Jobs);
        _jobsView.Filter = FilterJobs;
        ApplyCommand = new AsyncRelayCommand(ApplyAsync, CanApply);
        OpenConversationCommand = new RelayCommand(_ =>
            ConversationStatus = "TaskMind API hiện chưa cung cấp luồng liên hệ nhà tuyển dụng.",
            _ => _selectedJob is not null);
        JobSelectedCommand = new RelayCommand(job =>
        {
            if (job is UserJob selected)
                SelectedJob = selected;
        });
        _ = LoadAsync();
    }

    public ObservableCollection<UserJob> Jobs { get; }
    public ObservableCollection<UserApiService.MyJobApplicationResponse> MyApplications { get; } = [];
    public ICollectionView JobsView => _jobsView;
    public AsyncRelayCommand ApplyCommand { get; }
    public RelayCommand OpenConversationCommand { get; }
    public RelayCommand JobSelectedCommand { get; }
    public IReadOnlyList<string> JobTypes { get; } =
        ["Tất cả hình thức", "Toàn thời gian", "Bán thời gian", "Thực tập"];
    public IReadOnlyList<string> Locations { get; } =
        ["Tất cả địa điểm", "TP. Hồ Chí Minh", "Hà Nội", "Từ xa"];
    public IReadOnlyList<string> Industries { get; } =
        ["Tất cả ngành nghề", "Công nghệ thông tin", "Thiết kế", "Phân tích dữ liệu"];
    public IReadOnlyList<string> ExperienceLevels { get; } =
        ["Tất cả kinh nghiệm", "Chưa yêu cầu", "Dưới 1 năm", "1–2 năm", "Trên 2 năm"];

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                _jobsView.Refresh();
        }
    }
    public string JobType
    {
        get => _jobType;
        set
        {
            if (SetProperty(ref _jobType, value))
                _jobsView.Refresh();
        }
    }
    public string Location
    {
        get => _location;
        set
        {
            if (SetProperty(ref _location, value))
                _jobsView.Refresh();
        }
    }
    public string SelectedIndustry
    {
        get => _selectedIndustry;
        set
        {
            if (SetProperty(ref _selectedIndustry, value))
                _jobsView.Refresh();
        }
    }
    public string ExperienceLevel
    {
        get => _experienceLevel;
        set
        {
            if (SetProperty(ref _experienceLevel, value))
                _jobsView.Refresh();
        }
    }
    public UserJob? SelectedJob
    {
        get => _selectedJob;
        set
        {
            if (SetProperty(ref _selectedJob, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
    private string _applyStatus = string.Empty;
    public string ApplyStatus
    {
        get => _applyStatus;
        set => SetProperty(ref _applyStatus, value);
    }
    public string LoadStatus
    {
        get => _loadStatus;
        private set => SetProperty(ref _loadStatus, value);
    }
    private string _conversationStatus = string.Empty;
    public string ConversationStatus
    {
        get => _conversationStatus;
        set => SetProperty(ref _conversationStatus, value);
    }

    private async Task LoadAsync()
    {
        LoadStatus = "Đang tải tin tuyển dụng và hồ sơ ứng tuyển...";
        try
        {
            var postings = await _api.GetOpenJobPostingsAsync();
            var applications = await _api.GetMyJobApplicationsAsync();
            MyApplications.Clear();
            _appliedJobIds.Clear();
            foreach (var application in applications)
            {
                MyApplications.Add(application);
                _appliedJobIds.Add(application.JobPostingId);
            }

            Jobs.Clear();
            _jobIds.Clear();
            foreach (var posting in postings)
            {
                var requiredSkills = posting.RequiredSkillIds.Count == 0
                    ? "Không có kỹ năng bắt buộc được nêu."
                    : $"Mã kỹ năng bắt buộc: {string.Join(", ", posting.RequiredSkillIds)}";
                var job = new UserJob(
                    posting.Title,
                    posting.CompanyName,
                    "Chưa cung cấp",
                    "Chưa cung cấp",
                    "Chưa cung cấp",
                    "Chưa cung cấp",
                    $"Tin đang mở · đăng ngày {posting.CreatedAtUtc.ToLocalTime():dd/MM/yyyy}.",
                    requiredSkills,
                    string.Empty,
                    posting.CreatedAtUtc.ToLocalTime().ToString("dd/MM/yyyy"));
                Jobs.Add(job);
                _jobIds[job] = posting.Id;
            }
            SelectedJob = Jobs.FirstOrDefault();
            LoadStatus = $"Đã tải {Jobs.Count} tin tuyển dụng và {MyApplications.Count} hồ sơ ứng tuyển.";
        }
        catch (TaskMindApiException exception)
        {
            LoadStatus = $"Không thể tải việc làm: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            LoadStatus = $"Không thể kết nối để tải việc làm: {exception.Message}";
        }
    }

    private bool CanApply() =>
        SelectedJob is not null &&
        _jobIds.ContainsKey(SelectedJob) &&
        !_appliedJobIds.Contains(_jobIds[SelectedJob]) &&
        !_isApplying;

    private async Task ApplyAsync()
    {
        if (!CanApply() || SelectedJob is not { } job || !_jobIds.TryGetValue(job, out var jobId))
            return;

        _isApplying = true;
        CommandManager.InvalidateRequerySuggested();
        try
        {
            await _api.ApplyToJobAsync(jobId);
            _appliedJobIds.Add(jobId);
            var applications = await _api.GetMyJobApplicationsAsync();
            MyApplications.Clear();
            foreach (var application in applications)
                MyApplications.Add(application);
            ApplyStatus = $"Đã gửi hồ sơ ứng tuyển tại {job.Company}.";
        }
        catch (TaskMindApiException exception)
        {
            ApplyStatus = $"Không thể ứng tuyển: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            ApplyStatus = $"Không thể kết nối để ứng tuyển: {exception.Message}";
        }
        finally
        {
            _isApplying = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private bool FilterJobs(object item)
    {
        if (item is not UserJob job)
            return false;
        return (JobType == "Tất cả hình thức" || job.JobType == JobType)
            && (Location == "Tất cả địa điểm" || job.Location == Location)
            && (SelectedIndustry == "Tất cả ngành nghề" || job.Industry == SelectedIndustry)
            && (ExperienceLevel == "Tất cả kinh nghiệm" || job.ExperienceLevel == ExperienceLevel)
            && (string.IsNullOrWhiteSpace(SearchText)
                || job.Title.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                || job.Company.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                || job.Industry.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
    }
}

