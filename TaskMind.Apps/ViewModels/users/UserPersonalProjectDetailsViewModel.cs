using System.Collections.ObjectModel;
using System.IO;
using Microsoft.Win32;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Staffs;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserPersonalProjectDetailsViewModel : ViewModelBase
{
    private UserPersonalProject _project;
    private StaffProjectEnvironmentViewModel? _selectedEnvironment;
    private string? _storageRoot;
    private string _selectedTab = "Information";
    private string _sourceSetupStatusMessage = string.Empty;

    public UserPersonalProjectDetailsViewModel(UserPersonalProject project)
    {
        _project = project ?? throw new ArgumentNullException(nameof(project));
        _storageRoot = project.SourceStorageRoot;
        Environments =
        [
            CreateEnvironment("dev", "Dev"),
            CreateEnvironment("test", "Test"),
            CreateEnvironment("prod", "Production")
        ];
        _selectedEnvironment = Environments[0];
        _selectedEnvironment.SetSelected(true);
        SelectTabCommand = new RelayCommand(SelectTab);
        SelectEnvironmentCommand = new RelayCommand(SelectEnvironment);
        ChooseLocalStorageCommand = new RelayCommand(_ => ChooseLocalStorage());
        CloneSourceCommand = new RelayCommand(_ => CloneSource());
    }

    public UserPersonalProject Project
    {
        get => _project;
        private set => SetProperty(ref _project, value);
    }

    public ObservableCollection<StaffProjectEnvironmentViewModel> Environments { get; }
    public RelayCommand SelectTabCommand { get; }
    public RelayCommand SelectEnvironmentCommand { get; }
    public RelayCommand ChooseLocalStorageCommand { get; }
    public RelayCommand CloneSourceCommand { get; }

    public event Action<UserPersonalProject>? ProjectUpdated;

    public StaffProjectEnvironmentViewModel? SelectedEnvironment
    {
        get => _selectedEnvironment;
        set
        {
            if (!SetProperty(ref _selectedEnvironment, value))
                return;

            foreach (var environment in Environments)
                environment.SetSelected(ReferenceEquals(environment, value));
        }
    }

    public bool IsInformationTabSelected => _selectedTab == "Information";
    public bool IsSourceTabSelected => _selectedTab == "Source";
    public bool IsStorageConfigured => !string.IsNullOrWhiteSpace(_storageRoot);
    public bool IsStorageNotConfigured => !IsStorageConfigured;
    public bool HasSourceSetupStatusMessage => !string.IsNullOrWhiteSpace(_sourceSetupStatusMessage);
    public string StorageDisplayAddress => _storageRoot ?? "Chưa chọn thư mục lưu trữ";

    public string SourceSetupStatusMessage
    {
        get => _sourceSetupStatusMessage;
        private set
        {
            if (SetProperty(ref _sourceSetupStatusMessage, value))
                OnPropertyChanged(nameof(HasSourceSetupStatusMessage));
        }
    }

    private StaffProjectEnvironmentViewModel CreateEnvironment(string key, string title)
    {
        var environment = new StaffProjectEnvironment(key, title, string.Empty, [], [], []);
        var viewModel = new StaffProjectEnvironmentViewModel(
            environment,
            "Bạn",
            Project.Id,
            IsStorageConfigured ? "Local" : null,
            _storageRoot);
        return viewModel;
    }

    private void SelectTab(object? parameter)
    {
        if (parameter is not string tab || tab is not ("Information" or "Source"))
            throw new ArgumentException("Danh mục chi tiết dự án không hợp lệ.", nameof(parameter));

        if (_selectedTab == tab)
            return;

        _selectedTab = tab;
        OnPropertyChanged(nameof(IsInformationTabSelected));
        OnPropertyChanged(nameof(IsSourceTabSelected));
    }

    private void SelectEnvironment(object? parameter)
    {
        if (parameter is not StaffProjectEnvironmentViewModel environment ||
            !Environments.Contains(environment))
        {
            throw new ArgumentException("Môi trường không thuộc dự án hiện tại.", nameof(parameter));
        }

        SelectedEnvironment = environment;
    }

    private void ChooseLocalStorage()
    {
        var dialog = new OpenFolderDialog
        {
            Title = $"Chọn nơi lưu mã nguồn cho {Project.Title}",
            InitialDirectory = Directory.Exists(_storageRoot) ? _storageRoot : null
        };
        if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.FolderName))
            return;

        _storageRoot = Path.GetFullPath(dialog.FolderName);
        Project = Project with { SourceStorageRoot = _storageRoot };
        foreach (var environment in Environments)
        {
            environment.ConfigureStorage(Project.Id, "Local", _storageRoot);
            environment.ReloadStoredFiles();
        }

        OnPropertyChanged(nameof(IsStorageConfigured));
        OnPropertyChanged(nameof(IsStorageNotConfigured));
        OnPropertyChanged(nameof(StorageDisplayAddress));
        ProjectUpdated?.Invoke(Project);
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
    }

    private void CloneSource()
    {
        if (!IsStorageConfigured)
        {
            SourceSetupStatusMessage = "Chọn nơi lưu mã nguồn trước khi clone.";
            return;
        }

        SourceSetupStatusMessage =
            $"Chức năng clone mã nguồn đang chờ hoàn thiện. Thư mục đích: {StorageDisplayAddress}";
    }
}
