using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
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

    public UserJobsViewModel()
    {
        Jobs =
        [
            new("Junior .NET Developer", "GreenTech", "TP. Hồ Chí Minh", "Toàn thời gian", "Công nghệ thông tin", "1–2 năm",
                "Phát triển API, ứng dụng nội bộ và tích hợp hệ thống.", "C# .NET; SQL; 1 năm kinh nghiệm",
                "hr.greentech@taskmind.vn", "12/12/2026"),
            new("Thực tập sinh UI/UX", "TaskMind Studio", "Từ xa", "Thực tập", "Thiết kế", "Chưa yêu cầu",
                "Thiết kế wireframe, prototype và kiểm tra trải nghiệm người dùng.", "Figma; tư duy giao diện",
                "hr@taskmindstudio.vn", "18/12/2026"),
            new("Data Analyst Intern", "Công ty Dữ liệu Việt", "Hà Nội", "Thực tập", "Phân tích dữ liệu", "Dưới 1 năm",
                "Làm sạch dữ liệu và xây dựng báo cáo phân tích.", "SQL; Excel; thống kê cơ bản",
                "career@datalab.vn", "22/12/2026")
        ];
        _selectedJob = Jobs.FirstOrDefault();
        _jobsView = CollectionViewSource.GetDefaultView(Jobs);
        _jobsView.Filter = FilterJobs;
        ApplyCommand = new RelayCommand(_ => ApplyStatus = $"Đã ghi nhận ứng tuyển tại {_selectedJob?.Company}.",
            _ => _selectedJob is not null);
        OpenConversationCommand = new RelayCommand(_ =>
            ConversationStatus = $"Đã mở kênh liên hệ với {_selectedJob?.Company}.",
            _ => _selectedJob is not null);
        JobSelectedCommand = new RelayCommand(job =>
        {
            if (job is UserJob selected)
                SelectedJob = selected;
        });
    }

    public ObservableCollection<UserJob> Jobs { get; }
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

