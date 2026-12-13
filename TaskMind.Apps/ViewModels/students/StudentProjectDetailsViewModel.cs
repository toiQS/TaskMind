using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using TaskMind.Apps.Models.Students;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentProjectDetailsViewModel : ViewModelBase
{
    private string _selectedTab = "Overview";
    private StudentProjectSourceEnvironmentViewModel? _selectedEnvironment;
    private string _sourceSetupStatusMessage = string.Empty;

    public StudentProjectDetailsViewModel(
        StudentProject project,
        bool isTeacherViewer = false,
        string? uploaderName = null)
    {
        Project = project ?? throw new ArgumentNullException(nameof(project));
        IsTeacherViewer = isTeacherViewer;
        SelectTabCommand = new RelayCommand(SelectTab);
        SourceEnvironments = new ObservableCollection<StudentProjectSourceEnvironmentViewModel>(
            GetSourceEnvironments(project).Select(environment =>
                new StudentProjectSourceEnvironmentViewModel(
                    environment,
                    uploaderName ?? StudentProjectsViewModel.PreviewStudentName,
                    project.Id,
                    project.Title)));
        _selectedEnvironment = SourceEnvironments.FirstOrDefault();
        foreach (var environment in SourceEnvironments)
            environment.PropertyChanged += OnEnvironmentPropertyChanged;
        PromoteSelectedFileCommand = new AsyncRelayCommand(PromoteSelectedFileAsync, () => CanPromoteSelectedFile);
        ConnectGoogleDriveCommand = new AsyncRelayCommand(ConnectGoogleDriveAsync);
        foreach (var milestone in Project.Milestones)
        {
            foreach (var task in milestone.Tasks)
                task.PropertyChanged += (_, _) =>
                {
                    milestone.RefreshProgress();
                    OnPropertyChanged(nameof(OverallProgressPercent));
                };
        }
    }

    public StudentProject Project { get; }
    public bool IsTeacherViewer { get; }
    public bool CanEditProgress => !IsTeacherViewer;
    public bool CanPromoteSourceFiles =>
        IsTeacherViewer || Project.Role.Contains("Trưởng nhóm", StringComparison.OrdinalIgnoreCase);
    public bool IsGoogleDriveConnected =>
        SourceEnvironments.Count > 0 && SourceEnvironments.All(environment => environment.IsGoogleDriveStorage);
    public ObservableCollection<StudentProjectSourceEnvironmentViewModel> SourceEnvironments { get; }
    public RelayCommand SelectTabCommand { get; }
    public AsyncRelayCommand PromoteSelectedFileCommand { get; }
    public AsyncRelayCommand ConnectGoogleDriveCommand { get; }
    public string SourceSetupStatusMessage
    {
        get => _sourceSetupStatusMessage;
        private set => SetProperty(ref _sourceSetupStatusMessage, value);
    }
    public bool IsOverviewSelected => _selectedTab == "Overview";
    public bool IsMembersSelected => _selectedTab == "Members";
    public bool IsProgressSelected => _selectedTab == "Progress";
    public bool IsSourceSelected => _selectedTab == "Source";
    public StudentProjectSourceEnvironmentViewModel? SelectedEnvironment
    {
        get => _selectedEnvironment;
        set
        {
            if (SetProperty(ref _selectedEnvironment, value))
            {
                OnPropertyChanged(nameof(CanPromoteSelectedFile));
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    private string _promotionStatusMessage = string.Empty;
    public string PromotionStatusMessage
    {
        get => _promotionStatusMessage;
        private set => SetProperty(ref _promotionStatusMessage, value);
    }

    public bool CanPromoteSelectedFile =>
        CanPromoteSourceFiles &&
        SelectedEnvironment?.SelectedFile is not null &&
        GetNextEnvironment(SelectedEnvironment) is { IsSourcePathConfigured: true } target &&
        !string.IsNullOrWhiteSpace(target.SourcePath);

    public int OverallProgressPercent
    {
        get
        {
            var tasks = Project.Milestones.SelectMany(milestone => milestone.Tasks).ToArray();
            return tasks.Length == 0 ? 0 : (int)Math.Round(tasks.Count(task => task.IsCompleted) * 100d / tasks.Length);
        }
    }

    private void SelectTab(object? parameter)
    {
        if (parameter is not string tab || tab is not ("Overview" or "Members" or "Progress" or "Source"))
            throw new ArgumentException("Danh mục chi tiết dự án không hợp lệ.", nameof(parameter));
        _selectedTab = tab;
        OnPropertyChanged(nameof(IsOverviewSelected));
        OnPropertyChanged(nameof(IsMembersSelected));
        OnPropertyChanged(nameof(IsProgressSelected));
        OnPropertyChanged(nameof(IsSourceSelected));
    }

    private void OnEnvironmentPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(StudentProjectSourceEnvironmentViewModel.SelectedFile)
            or nameof(StudentProjectSourceEnvironmentViewModel.SourcePath))
        {
            OnPropertyChanged(nameof(CanPromoteSelectedFile));
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
    }

    private async Task PromoteSelectedFileAsync()
    {
        if (!CanPromoteSourceFiles)
            throw new UnauthorizedAccessException("Chỉ trưởng nhóm hoặc giảng viên được đẩy tệp lên môi trường kế tiếp.");
        if (SelectedEnvironment?.SelectedFile is not { } file)
            throw new InvalidOperationException("Chưa chọn phiên bản tệp để đẩy lên môi trường kế tiếp.");
        if (GetNextEnvironment(SelectedEnvironment) is not { } targetEnvironment)
            throw new InvalidOperationException("Môi trường đang chọn không có môi trường kế tiếp.");

        if (await targetEnvironment.SavePromotedFileAsync(file, SelectedEnvironment.Title))
        {
            PromotionStatusMessage =
                $"Đã đẩy {file.FileName} ({file.Version}) từ {SelectedEnvironment.Title} sang {targetEnvironment.Title}.";
        }
        else
        {
            PromotionStatusMessage = targetEnvironment.StatusMessage;
        }
    }

    private async Task ConnectGoogleDriveAsync()
    {
        try
        {
            await GoogleDriveStorage.Shared.ValidateConnectionAsync();
            foreach (var environment in SourceEnvironments)
                await environment.ConfigureGoogleDriveAsync();

            OnPropertyChanged(nameof(IsGoogleDriveConnected));
            SourceSetupStatusMessage = "Đã kết nối Google Drive dùng chung cho dự án.";
            OnPropertyChanged(nameof(CanPromoteSelectedFile));
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or TaskCanceledException)
        {
            SourceSetupStatusMessage = $"Không thể kết nối Google Drive: {exception.Message}";
        }
    }

    private StudentProjectSourceEnvironmentViewModel? GetNextEnvironment(
        StudentProjectSourceEnvironmentViewModel environment)
    {
        var nextKey = environment.Environment.Key.ToLowerInvariant() switch
        {
            "dev" or "development" => "test",
            "test" or "testing" => "prod",
            "prod" or "production" => null,
            _ => null
        };
        return nextKey switch
        {
            "test" => SourceEnvironments.FirstOrDefault(candidate =>
                candidate.Environment.Key.Equals("test", StringComparison.OrdinalIgnoreCase) ||
                candidate.Environment.Key.Equals("testing", StringComparison.OrdinalIgnoreCase)),
            "prod" => SourceEnvironments.FirstOrDefault(candidate =>
                candidate.Environment.Key.Equals("prod", StringComparison.OrdinalIgnoreCase) ||
                candidate.Environment.Key.Equals("production", StringComparison.OrdinalIgnoreCase)),
            _ => null
        };
    }

    private static IReadOnlyList<StudentProjectSourceEnvironment> GetSourceEnvironments(StudentProject project)
    {
        if (project.SourceEnvironments.Count == 0)
        {
            var projectRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "TaskMind",
                "StudentProjects",
                project.Id.ToString());
            var development = new StudentProjectSourceEnvironment(
                "Development",
                "Môi trường dev",
                Path.Combine(projectRoot, "dev"));
            development.Changes.Add(new(
                "src/Student/ProjectDashboard.xaml",
                "Modified",
                2,
                1,
                [
                    "<Grid>",
                    "-     <TextBlock Text=\"Tiến độ\" />",
                    "+     <TextBlock Text=\"Tiến độ dự án\" />",
                    "</Grid>"
                ]));
            development.History.Add(new(
                StudentProjectsViewModel.PreviewStudentName,
                "Cập nhật giao diện tiến độ môi trường dev",
                "09:15 hôm nay",
                1));
            development.Logs.Add("[09:15:02] [INFO] Development workspace initialized");
            development.Logs.Add("[09:16:10] [BUILD] Student project preview ready");
            project.SourceEnvironments.Add(development);

            project.SourceEnvironments.Add(new(
                "Test",
                "Môi trường kiểm thử",
                Path.Combine(projectRoot, "test")));

            var production = new StudentProjectSourceEnvironment(
                "Production",
                "Môi trường sản phẩm",
                Path.Combine(projectRoot, "product"));
            production.Changes.Add(new(
                "release/StudentProjectSummary.md",
                "Added",
                2,
                0,
                [
                    "+ # Bản phát hành học tập",
                    "+ Trạng thái nghiệm thu: đang chuẩn bị"
                ]));
            production.History.Add(new(
                "Nhà trường",
                "Tạo bản ghi phát hành sản phẩm ban đầu",
                "Hôm qua",
                1));
            production.Logs.Add("[08:30:00] [INFO] Product workspace initialized");
            production.Logs.Add("[08:30:01] [RELEASE] Chưa triển khai lên môi trường thật");
            project.SourceEnvironments.Add(production);
        }

        return project.SourceEnvironments;
    }
}

