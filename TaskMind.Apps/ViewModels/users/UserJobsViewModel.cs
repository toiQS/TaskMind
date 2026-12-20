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
    private readonly Dictionary<UserJob, Guid> _jobIds = new(ReferenceEqualityComparer.Instance);
    private string _dataNotice = "Đang tải tin tuyển dụng từ API...";
    private string _resumeReference = string.Empty;
    private string _coverLetter = string.Empty;

    public UserJobsViewModel()
    {
        Jobs = [];
        _selectedJob = Jobs.FirstOrDefault();
        _jobsView = CollectionViewSource.GetDefaultView(Jobs);
        _jobsView.Filter = FilterJobs;
        ApplyCommand = new RelayCommand(_ => _ = ApplyAsync(),
            _ => _selectedJob is not null);
        OpenConversationCommand = new RelayCommand(_ =>
            ConversationStatus = "API chưa có endpoint tìm/liên hệ tài khoản tuyển dụng của tin này.",
            _ => _selectedJob is not null);
        JobSelectedCommand = new RelayCommand(job =>
        {
            if (job is UserJob selected)
                SelectedJob = selected;
        });
        _ = LoadAsync();
    }

    public ObservableCollection<UserJob> Jobs { get; }
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }
    public string ResumeReference
    {
        get => _resumeReference;
        set => SetProperty(ref _resumeReference, value);
    }
    public string CoverLetter
    {
        get => _coverLetter;
        set => SetProperty(ref _coverLetter, value);
    }
    public ICollectionView JobsView => _jobsView;
    public RelayCommand ApplyCommand { get; }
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
    private string _conversationStatus = string.Empty;
    public string ConversationStatus
    {
        get => _conversationStatus;
        set => SetProperty(ref _conversationStatus, value);
    }

    private async Task LoadAsync()
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<JobPage>("job-postings?page=1&pageSize=50");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Jobs.Clear();
            _jobIds.Clear();
            foreach (var posting in response.Data.Items)
            {
                var job = new UserJob(
                    posting.Title,
                    posting.CompanyName,
                    posting.Location,
                    posting.EmploymentType,
                    "",
                    "",
                    posting.Description,
                    posting.Requirements,
                    "",
                    "");
                Jobs.Add(job);
                _jobIds[job] = posting.Id;
            }
            SelectedJob = Jobs.FirstOrDefault();
            DataNotice = "Danh sách việc làm được tải từ API. Ngành nghề, kinh nghiệm, liên hệ và hạn nộp không có trong DTO.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải việc làm đã hết thời gian chờ.";
        }
    }

    private async Task ApplyAsync()
    {
        if (SelectedJob is not { } job || !_jobIds.TryGetValue(job, out var jobId))
            return;
        if (string.IsNullOrWhiteSpace(ResumeReference))
        {
            ApplyStatus = "API yêu cầu ResumeReference để ứng tuyển; màn hình chưa cung cấp hồ sơ ứng tuyển.";
            return;
        }

        try
        {
            var response = await ApiServices.Shared.PostAsync<JobApplicationResponse>(
                $"job-postings/{jobId:D}/applications",
                new { resumeReference = ResumeReference.Trim(), coverLetter = CoverLetter });
            ApplyStatus = response.Succeeded
                ? $"Đã gửi hồ sơ ứng tuyển tại {job.Company}."
                : response.Message;
        }
        catch (HttpRequestException exception)
        {
            ApplyStatus = exception.Message;
        }
        catch (TaskCanceledException)
        {
            ApplyStatus = "Yêu cầu ứng tuyển đã hết thời gian chờ.";
        }
    }

    public sealed record JobPage(IReadOnlyList<JobResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record JobResponse(
        Guid Id, string Title, string CompanyName, string Location, string EmploymentType,
        string Status, string Position, string WorkingTime, decimal? SalaryMin, decimal? SalaryMax,
        string Benefits, string Description, string Requirements);
    public sealed record JobApplicationResponse(
        Guid Id, Guid JobId, string ApplicantName, string Status, DateTimeOffset AppliedAt);

    private bool FilterJobs(object item)
    {
        if (item is not UserJob job)
            return false;
        return (JobType == "Tất cả hình thức" || job.JobType == JobType)
            && (Location == "Tất cả địa điểm" || job.Location == Location)
            && (SelectedIndustry == "Tất cả ngành nghề" || string.IsNullOrEmpty(job.Industry) || job.Industry == SelectedIndustry)
            && (ExperienceLevel == "Tất cả kinh nghiệm" || string.IsNullOrEmpty(job.ExperienceLevel) || job.ExperienceLevel == ExperienceLevel)
            && (string.IsNullOrWhiteSpace(SearchText)
                || job.Title.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                || job.Company.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                || job.Industry.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
    }
}

