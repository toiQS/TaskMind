using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffProjectEnvironmentViewModel : ViewModelBase
{
    private readonly string _uploaderName;
    private readonly Guid _projectId;
    private string? _storageType;
    private StaffProjectChange? _selectedChange;
    private StaffProjectHistoryEntry? _selectedHistoryEntry;
    private StaffProjectFileVersion? _selectedUploadedFile;
    private StaffPendingUploadFileViewModel? _selectedPendingUploadFile;
    private string _selectedSourceTab = "Changes";
    private string _sourcePath;
    private string _updateNote = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isSelected;
    private bool _isStorageConfigured;

    public StaffProjectEnvironmentViewModel(
        StaffProjectEnvironment environment,
        string uploaderName,
        Guid? projectId = null,
        string? storageType = null,
        string? storageRoot = null,
        string? sourcePathOverride = null)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentException.ThrowIfNullOrWhiteSpace(uploaderName);
        Environment = environment;
        _uploaderName = uploaderName;
        _projectId = projectId ?? Guid.Empty;
        Changes = new ObservableCollection<StaffProjectChange>(environment.Changes);
        History = new ObservableCollection<StaffProjectHistoryEntry>(environment.History);
        Logs = new ObservableCollection<string>(environment.Logs);
        FileVersions = [];
        PendingUploadFiles = [];
        _storageType = storageType;
        _isStorageConfigured = storageType is "Local" or "GoogleDrive";
        _sourcePath = sourcePathOverride ?? ResolveSourcePath(
            environment, projectId, storageType, storageRoot);
        if (_storageType == "Local" && !string.IsNullOrWhiteSpace(_sourcePath))
            LoadStoredFiles();
        _selectedChange = Changes.FirstOrDefault();
        _selectedHistoryEntry = History.FirstOrDefault();
        SelectSourceTabCommand = new RelayCommand(SelectSourceTab);
        SaveNoteCommand = new RelayCommand(_ => SaveNote());
        BrowseSourcePathCommand = new RelayCommand(_ => BrowseSourcePath());
        SelectUploadFilesCommand = new RelayCommand(_ => SelectUploadFiles());
        UploadSelectedFileCommand = new AsyncRelayCommand(UploadSelectedFileAsync);
        StageLatestFileCommand = new RelayCommand(_ => StageLatestFileForUpdate(), _ => SelectedUploadedFile is not null);
        RestoreSelectedVersionCommand = new AsyncRelayCommand(
            RestoreSelectedVersionAsync,
            () => CanRestoreSelectedVersion);
        RefreshDriveFilesCommand = new AsyncRelayCommand(LoadDriveFilesAsync);
    }

    public StaffProjectEnvironment Environment { get; }
    public ObservableCollection<StaffProjectChange> Changes { get; }
    public ObservableCollection<StaffProjectHistoryEntry> History { get; }
    public ObservableCollection<string> Logs { get; }
    public ObservableCollection<StaffProjectFileVersion> FileVersions { get; }
    public ObservableCollection<StaffPendingUploadFileViewModel> PendingUploadFiles { get; }
    public string Key => Environment.Key;
    public string Title => Environment.Title;
    public string UploaderName => _uploaderName;
    public IEnumerable<StaffProjectFileVersion> LatestFiles =>
        FileVersions.Where(file => !file.IsHidden)
            .OrderByDescending(file => file.UploadedAt)
            .ToArray();
    public bool HasSelectedPendingUploadFile => SelectedPendingUploadFile is not null;
    public bool HasSelectedUploadedFile => SelectedUploadedFile is not null;
    public bool CanRestoreSelectedVersion => IsStorageConfigured && SelectedUploadedFile?.IsHidden == true;
    public bool HasNoSelectedFile => !HasSelectedPendingUploadFile && !HasSelectedUploadedFile;
    public bool IsStorageConfigured => _isStorageConfigured;
    public bool IsGoogleDriveStorage => _storageType == "GoogleDrive";

    public string SourcePath
    {
        get => _sourcePath;
        set
        {
            if (SetProperty(ref _sourcePath, value))
                SourcePathChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? SourcePathChanged;

    public bool IsSelected
    {
        get => _isSelected;
        private set => SetProperty(ref _isSelected, value);
    }

    internal void SetSelected(bool isSelected) => IsSelected = isSelected;
    public IReadOnlyList<StaffProjectDiffLine> SelectedDiffLines =>
        SelectedChange?.DiffLines ?? Array.Empty<StaffProjectDiffLine>();

    public StaffProjectChange? SelectedChange
    {
        get => _selectedChange;
        set
        {
            if (SetProperty(ref _selectedChange, value))
                OnPropertyChanged(nameof(SelectedDiffLines));
        }
    }

    public StaffProjectHistoryEntry? SelectedHistoryEntry
    {
        get => _selectedHistoryEntry;
        set => SetProperty(ref _selectedHistoryEntry, value);
    }

    public string SelectedSourceTab
    {
        get => _selectedSourceTab;
        private set
        {
            if (SetProperty(ref _selectedSourceTab, value))
            {
                OnPropertyChanged(nameof(IsChangesSelected));
                OnPropertyChanged(nameof(IsHistorySelected));
                OnPropertyChanged(nameof(IsLogsSelected));
                OnPropertyChanged(nameof(IsFilesSelected));
            }
        }
    }

    public bool IsChangesSelected => SelectedSourceTab == "Changes";
    public bool IsHistorySelected => SelectedSourceTab == "History";
    public bool IsLogsSelected => SelectedSourceTab == "Logs";
    public bool IsFilesSelected => SelectedSourceTab == "Files";

    public StaffPendingUploadFileViewModel? SelectedPendingUploadFile
    {
        get => _selectedPendingUploadFile;
        set
        {
            if (SetProperty(ref _selectedPendingUploadFile, value))
            {
                OnPropertyChanged(nameof(HasSelectedPendingUploadFile));
                OnPropertyChanged(nameof(HasNoSelectedFile));
                if (value is not null)
                    SelectedUploadedFile = null;
            }
        }
    }

    public StaffProjectFileVersion? SelectedUploadedFile
    {
        get => _selectedUploadedFile;
        set
        {
            if (SetProperty(ref _selectedUploadedFile, value))
            {
                OnPropertyChanged(nameof(HasSelectedUploadedFile));
                OnPropertyChanged(nameof(HasNoSelectedFile));
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
                if (value is not null)
                    SelectedPendingUploadFile = null;
            }
        }
    }

    public string UpdateNote
    {
        get => _updateNote;
        set => SetProperty(ref _updateNote, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public RelayCommand SelectSourceTabCommand { get; }
    public RelayCommand SaveNoteCommand { get; }
    public RelayCommand BrowseSourcePathCommand { get; }
    public RelayCommand SelectUploadFilesCommand { get; }
    public AsyncRelayCommand UploadSelectedFileCommand { get; }
    public RelayCommand StageLatestFileCommand { get; }
    public AsyncRelayCommand RestoreSelectedVersionCommand { get; }
    public AsyncRelayCommand RefreshDriveFilesCommand { get; }

    public async Task<bool> SavePromotedFileAsync(StaffProjectFileVersion file, string sourceEnvironmentTitle)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceEnvironmentTitle);
        if (!IsStorageConfigured)
        {
            StatusMessage = "Chọn nơi lưu trữ dự án trước khi đẩy tệp vào môi trường này.";
            return false;
        }

        var pendingFile = new StaffPendingUploadFileViewModel(
            file.TargetPath,
            file.FileName,
            file.Content,
            $"Đẩy từ {sourceEnvironmentTitle} · {file.Version}",
            file.TargetPath);
        PendingUploadFiles.Add(pendingFile);
        SelectedPendingUploadFile = pendingFile;
        await UploadSelectedFileAsync();
        return !PendingUploadFiles.Contains(pendingFile);
    }

    internal void ConfigureStorage(Guid projectId, string storageType, string? storageRoot)
    {
        _storageType = storageType;
        _isStorageConfigured = storageType is "Local" or "GoogleDrive";
        OnPropertyChanged(nameof(IsStorageConfigured));
        OnPropertyChanged(nameof(IsGoogleDriveStorage));
        SourcePath = ResolveSourcePath(Environment, projectId, storageType, storageRoot);
    }

    internal void ReloadStoredFiles()
    {
        if (_storageType == "Local" && !string.IsNullOrWhiteSpace(SourcePath))
            LoadStoredFiles();
    }

    internal async Task LoadDriveFilesAsync()
    {
        if (_storageType != "GoogleDrive")
            return;

        try
        {
            await EnsureDriveFilesLoadedAsync();
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or JsonException or TaskCanceledException)
        {
            StatusMessage = $"Không thể tải danh sách file từ Google Drive: {exception.Message}";
        }
    }

    internal async Task EnsureDriveFilesLoadedAsync()
    {
        var storedFiles = await new GoogleDriveProjectFileStorage("staffs", _projectId, Key)
            .LoadVersionsAsync();
        ReplaceFileVersions(storedFiles);
        StatusMessage = $"Đã đồng bộ {LatestFiles.Count()} tệp từ Google Drive.";
    }

    internal async Task<int> CloneFromDriveAsync(
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        if (_storageType != "GoogleDrive")
            throw new InvalidOperationException("Môi trường chưa được cấu hình với Google Drive.");

        var storage = new GoogleDriveProjectFileStorage("staffs", _projectId, Key);
        var count = await storage.CloneLatestFilesAsync(destinationPath, cancellationToken);
        SourcePath = destinationPath;
        StatusMessage = $"Đã clone {count} tệp mới nhất từ Google Drive vào {destinationPath}.";
        return count;
    }

    private void SelectSourceTab(object? parameter)
    {
        if (parameter is not string tab || tab is not ("Changes" or "History" or "Logs" or "Files"))
            throw new ArgumentException("Danh mục mã nguồn không hợp lệ.", nameof(parameter));

        SelectedSourceTab = tab;
    }

    private void BrowseSourcePath()
    {
        var dialog = new OpenFolderDialog
        {
            Title = $"Chọn thư mục mã nguồn cho {Title}"
        };
        if (Directory.Exists(SourcePath))
            dialog.InitialDirectory = SourcePath;
        if (dialog.ShowDialog() == true)
        {
            SourcePath = dialog.FolderName;
            LoadStoredFiles();
        }
    }

    private void SelectUploadFiles()
    {
        if (!IsStorageConfigured)
        {
            StatusMessage = "Chọn nơi lưu trữ dự án trước khi tải mã nguồn lên.";
            return;
        }
        var dialog = new OpenFileDialog
        {
            Title = "Chọn tệp mã nguồn cần tải lên",
            Multiselect = true,
            Filter = "Tệp mã nguồn và văn bản|*.cs;*.xaml;*.json;*.xml;*.js;*.ts;*.tsx;*.jsx;*.py;*.java;*.go;*.rs;*.sql;*.md;*.txt;*.yml;*.yaml;*.html;*.css|Tất cả tệp (*.*)|*.*"
        };
        if (dialog.ShowDialog() != true)
            return;

        var stagedCount = 0;
        var errors = new List<string>();
        foreach (var filePath in dialog.FileNames)
        {
            try
            {
                var fileInfo = new FileInfo(filePath);
                if (fileInfo.Length > LocalProjectFileStorage.MaximumContentSizeBytes)
                {
                    errors.Add($"{fileInfo.Name}: vượt quá giới hạn 1 MB.");
                    continue;
                }

                var content = File.ReadAllText(filePath, new UTF8Encoding(false, true));
                var pendingFile = new StaffPendingUploadFileViewModel(
                    filePath,
                    fileInfo.Name,
                    content,
                    $"Tải lên {fileInfo.Name}");
                PendingUploadFiles.Add(pendingFile);
                SelectedPendingUploadFile = pendingFile;
                stagedCount++;
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or DecoderFallbackException)
            {
                errors.Add($"{Path.GetFileName(filePath)}: {exception.Message}");
            }
        }

        if (errors.Count == 0)
        {
            StatusMessage = $"Đã thêm {stagedCount} tệp vào danh sách chờ tải lên.";
            return;
        }

        StatusMessage = stagedCount == 0
            ? $"Không thể thêm tệp: {string.Join(" ", errors)}"
            : $"Đã thêm {stagedCount} tệp; một số tệp không thể đọc: {string.Join(" ", errors)}";
    }

    private void StageLatestFileForUpdate()
    {
        if (SelectedUploadedFile is not { } latestFile)
            throw new InvalidOperationException("Chưa chọn tệp đã tải lên để tạo phiên bản mới.");

        var pendingFile = new StaffPendingUploadFileViewModel(
            latestFile.TargetPath,
            latestFile.FileName,
            latestFile.Content,
            $"Cập nhật nội dung {latestFile.FileName}",
            latestFile.TargetPath);
        PendingUploadFiles.Add(pendingFile);
        SelectedPendingUploadFile = pendingFile;
        StatusMessage = $"Đã tạo bản nháp mới từ {latestFile.FileName}; chỉnh sửa nội dung rồi tải lên để tạo phiên bản tiếp theo.";
    }

    private Task UploadSelectedFileAsync() => UploadPendingFileAsync(null);

    private async Task RestoreSelectedVersionAsync()
    {
        if (SelectedUploadedFile is not { IsHidden: true } source)
        {
            StatusMessage = "Chọn một phiên bản cũ để khôi phục.";
            return;
        }
        if (string.IsNullOrWhiteSpace(source.StorageObjectId))
        {
            StatusMessage = "Không xác định được mã phiên bản cần khôi phục.";
            return;
        }

        var pendingFile = new StaffPendingUploadFileViewModel(
            source.TargetPath,
            source.FileName,
            source.Content,
            $"Khôi phục từ phiên bản {source.Version}",
            source.TargetPath);
        PendingUploadFiles.Add(pendingFile);
        SelectedPendingUploadFile = pendingFile;
        await UploadPendingFileAsync(source.Version, source.StorageObjectId);
    }

    private async Task UploadPendingFileAsync(
        string? restoringFromVersion,
        string? restoreStorageObjectId = null)
    {
        if (!IsStorageConfigured)
        {
            StatusMessage = "Chọn nơi lưu trữ dự án trước khi tải mã nguồn lên.";
            return;
        }
        if (SelectedPendingUploadFile is not { } pendingFile)
        {
            StatusMessage = "Vui lòng chọn một tệp trong danh sách chờ tải lên.";
            return;
        }
        if (_storageType == "Local" && string.IsNullOrWhiteSpace(SourcePath))
        {
            StatusMessage = "Vui lòng chọn hoặc nhập đường dẫn mã nguồn trước khi tải tệp.";
            return;
        }

        string targetPath;
        try
        {
            targetPath = NormalizeTargetPath(pendingFile.TargetPath);
        }
        catch (ArgumentException exception)
        {
            StatusMessage = exception.Message;
            return;
        }

        if (Encoding.UTF8.GetByteCount(pendingFile.Content) > LocalProjectFileStorage.MaximumContentSizeBytes)
        {
            StatusMessage = "Nội dung sau khi chỉnh sửa vượt quá giới hạn 1 MB.";
            return;
        }

        if (_storageType == "GoogleDrive")
        {
            try
            {
                var storedFiles = await new GoogleDriveProjectFileStorage("staffs", _projectId, Key)
                    .LoadVersionsAsync();
                ReplaceFileVersions(storedFiles);
            }
            catch (Exception exception) when (
                exception is Google.GoogleApiException or HttpRequestException or
                    IOException or InvalidOperationException or JsonException or TaskCanceledException)
            {
                StatusMessage = $"Không thể đồng bộ phiên bản Drive trước khi tải lên: {exception.Message}";
                return;
            }
        }

        var previousVersions = FileVersions
            .Where(file => string.Equals(file.TargetPath, targetPath, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var previousLatestFile = previousVersions.FirstOrDefault(file => !file.IsHidden);
        var nextVersion = previousVersions
            .Select(file => int.TryParse(file.Version.TrimStart('v'), out var number) ? number : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;

        var fileName = Path.GetFileName(targetPath);
        var uploadedAt = DateTime.Now;
        var description = restoringFromVersion is null
            ? string.IsNullOrWhiteSpace(pendingFile.Description)
                ? $"Tải lên {fileName}"
                : pendingFile.Description.Trim()
            : $"Khôi phục từ phiên bản {restoringFromVersion}";
        StaffProjectFileVersion version;
        try
        {
            LocalStoredProjectFileVersion storedVersion;
            if (_storageType == "GoogleDrive")
            {
                var storage = new GoogleDriveProjectFileStorage("staffs", _projectId, Key);
                storedVersion = restoringFromVersion is null
                    ? await storage.SaveVersionAsync(
                        targetPath, UploaderName, description, uploadedAt, pendingFile.Content)
                    : await storage.RestoreVersionAsync(
                        restoreStorageObjectId ?? throw new InvalidOperationException(
                            "Không xác định được mã phiên bản cần khôi phục."),
                        UploaderName,
                        uploadedAt);
            }
            else
            {
                var storage = new LocalProjectFileStorage(SourcePath);
                storedVersion = restoringFromVersion is null
                    ? await storage.SaveVersionAsync(
                        targetPath, $"v{nextVersion}", UploaderName, description, uploadedAt, pendingFile.Content)
                    : await storage.RestoreVersionAsync(
                        restoreStorageObjectId ?? throw new InvalidOperationException(
                            "Không xác định được mã phiên bản cần khôi phục."),
                        UploaderName,
                        uploadedAt);
            }
            version = ToStaffFileVersion(storedVersion);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
                CryptographicException or JsonException or ArgumentException or
                InvalidOperationException or Google.GoogleApiException or
                HttpRequestException or TaskCanceledException)
        {
            StatusMessage = $"Không thể lưu {fileName}: {exception.Message}";
            return;
        }

        for (var index = 0; index < FileVersions.Count; index++)
        {
            if (string.Equals(FileVersions[index].TargetPath, targetPath, StringComparison.OrdinalIgnoreCase))
                FileVersions[index] = FileVersions[index] with { IsHidden = true };
        }

        FileVersions.Insert(0, version);
        OnPropertyChanged(nameof(LatestFiles));
        SelectedUploadedFile = version;

        var diffLines = CreateDiffLines(previousLatestFile?.Content, pendingFile.Content);
        Changes.Insert(0, new(
            targetPath,
            previousLatestFile is null ? "Added" : "Modified",
            diffLines.Count(line => line.Kind == "addition"),
            diffLines.Count(line => line.Kind == "deletion"),
            diffLines));
        SelectedChange = Changes[0];

        var uploadNote = restoringFromVersion is null
            ? $"{UploaderName} tải lên {fileName} · {version.Version} · {description}"
            : $"{UploaderName} khôi phục {fileName} từ {restoringFromVersion} thành {version.Version}";
        History.Insert(0, new(UploaderName, uploadNote, $"{uploadedAt:HH:mm} hôm nay", 1));
        var action = restoringFromVersion is null ? "UPLOAD" : "RESTORE";
        Logs.Insert(0, $"[{uploadedAt:HH:mm:ss}] [{action}] {targetPath} | {version.Version} | {UploaderName} | {description}");

        var pendingIndex = PendingUploadFiles.IndexOf(pendingFile);
        PendingUploadFiles.RemoveAt(pendingIndex);
        SelectedPendingUploadFile = PendingUploadFiles.Count == 0
            ? null
            : PendingUploadFiles[Math.Min(pendingIndex, PendingUploadFiles.Count - 1)];
        var destination = _storageType == "GoogleDrive" ? "Google Drive" : "kho file local";
        StatusMessage = restoringFromVersion is null
            ? _storageType == "GoogleDrive"
                ? $"Đã tải {fileName} ({version.Version}) lên {destination}. Phiên bản cũ được giữ lại."
                : $"Đã lưu {fileName} ({version.Version}) vào {destination}. Phiên bản cũ được giữ lại."
            : $"Đã khôi phục {fileName} từ {restoringFromVersion} thành {version.Version} trong {destination}.";
    }

    private void LoadStoredFiles()
    {
        try
        {
            var storedFiles = new LocalProjectFileStorage(SourcePath).LoadVersions();
            FileVersions.Clear();
            foreach (var file in storedFiles)
                FileVersions.Add(ToStaffFileVersion(file));

            OnPropertyChanged(nameof(LatestFiles));
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
                CryptographicException or JsonException or ArgumentException)
        {
            StatusMessage = $"Không thể đọc kho file local: {exception.Message}";
        }
    }

    private void ReplaceFileVersions(IReadOnlyList<LocalStoredProjectFileVersion> storedFiles)
    {
        FileVersions.Clear();
        foreach (var file in storedFiles)
            FileVersions.Add(ToStaffFileVersion(file));
        OnPropertyChanged(nameof(LatestFiles));
        SelectedUploadedFile = LatestFiles.FirstOrDefault();
    }

    private static StaffProjectFileVersion ToStaffFileVersion(LocalStoredProjectFileVersion file) =>
        new(
            file.FileName,
            file.TargetPath,
            file.Version,
            file.UploadedBy,
            file.Description,
            file.UploadedAt,
            file.Content,
            file.IsHidden,
            file.GoogleDriveFileId,
            file.StorageObjectId);

    private void SaveNote()
    {
        var note = UpdateNote.Trim();
        if (note.Length == 0)
        {
            StatusMessage = "Vui lòng nhập ghi chú cập nhật.";
            return;
        }

        var timestamp = DateTime.Now;
        History.Insert(0, new("Bạn", note, $"{timestamp:HH:mm} hôm nay", 0));
        Logs.Insert(0, $"[{timestamp:HH:mm:ss}] [INFO] {note}");
        SelectedHistoryEntry = History[0];
        SelectedSourceTab = "History";
        UpdateNote = string.Empty;
        StatusMessage = "Đã lưu riêng vào lịch sử và log của môi trường này trong phiên xem trước.";
    }

    private static IReadOnlyList<StaffProjectDiffLine> CreateDiffLines(string? previousContent, string currentContent)
    {
        var previousLines = string.IsNullOrEmpty(previousContent)
            ? Array.Empty<string>()
            : previousContent.Split('\n');
        var currentLines = string.IsNullOrEmpty(currentContent)
            ? Array.Empty<string>()
            : currentContent.Split('\n');
        var diffLines = new List<StaffProjectDiffLine>();

        for (var index = 0; index < Math.Max(previousLines.Length, currentLines.Length); index++)
        {
            var oldLine = index < previousLines.Length ? previousLines[index].TrimEnd('\r') : null;
            var newLine = index < currentLines.Length ? currentLines[index].TrimEnd('\r') : null;
            if (string.Equals(oldLine, newLine, StringComparison.Ordinal))
            {
                if (oldLine is not null)
                    diffLines.Add(new("context", (index + 1).ToString(), (index + 1).ToString(), oldLine));
                continue;
            }

            if (oldLine is not null)
                diffLines.Add(new("deletion", (index + 1).ToString(), string.Empty, oldLine));
            if (newLine is not null)
                diffLines.Add(new("addition", string.Empty, (index + 1).ToString(), newLine));
        }

        return diffLines;
    }

    private static string ResolveSourcePath(
        StaffProjectEnvironment environment,
        Guid? projectId,
        string? storageType,
        string? storageRoot)
    {
        if (storageType == "Local" &&
            !string.IsNullOrWhiteSpace(storageRoot))
            return Path.Combine(storageRoot, environment.Key);
        return environment.SourcePath;
    }

    private static string NormalizeTargetPath(string targetPath)
    {
        var normalizedPath = targetPath.Trim().Replace('\\', '/');
        if (normalizedPath.Length == 0 ||
            Path.IsPathRooted(normalizedPath) ||
            normalizedPath.Split('/').Any(segment => segment is "" or "." or ".."))
            throw new ArgumentException("Đường dẫn tệp phải là đường dẫn tương đối hợp lệ bên trong mã nguồn.");

        return normalizedPath;
    }
}

