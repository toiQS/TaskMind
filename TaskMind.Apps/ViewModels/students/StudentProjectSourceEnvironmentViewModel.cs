using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TaskMind.Apps.Models.Students;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentProjectSourceEnvironmentViewModel : ViewModelBase
{
    private readonly string _uploaderName;
    private readonly Guid _projectId;
    private readonly string _projectName;
    private string _storageType;
    private string _sourcePath;
    private string _pendingFileName = string.Empty;
    private string _targetPath = string.Empty;
    private string _pendingContent = string.Empty;
    private string _description = string.Empty;
    private string _statusMessage = string.Empty;
    private string _cloneStatusMessage = string.Empty;
    private StudentProjectFileVersion? _selectedFile;
    private StudentProjectSourceChange? _selectedChange;
    private StudentProjectSourceHistoryEntry? _selectedHistoryEntry;
    private string _selectedSourceTab = "Changes";
    private bool _lastSaveSucceeded;

    public StudentProjectSourceEnvironmentViewModel(
        StudentProjectSourceEnvironment environment,
        string uploaderName,
        Guid projectId,
        string projectName)
    {
        Environment = environment ?? throw new ArgumentNullException(nameof(environment));
        ArgumentException.ThrowIfNullOrWhiteSpace(uploaderName);
        _uploaderName = uploaderName;
        _projectId = projectId;
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        _projectName = projectName;
        _storageType = environment.StorageType;
        _sourcePath = environment.SourcePath;
        if (_storageType == "Local")
            LoadStoredFiles();
        _selectedChange = Changes.FirstOrDefault();
        _selectedHistoryEntry = History.FirstOrDefault();
        SelectSourceTabCommand = new RelayCommand(SelectSourceTab);
        SelectFileCommand = new RelayCommand(_ => SelectFile());
        ChooseSourcePathCommand = new AsyncRelayCommand(ChooseSourcePathAsync);
        CloneSourceCommand = new AsyncRelayCommand(CloneSourceAsync);
        StageSelectedFileCommand = new RelayCommand(_ => StageSelectedFile(), _ => SelectedFile is not null);
        SaveVersionCommand = new AsyncRelayCommand(SaveVersionAsync);
        RestoreSelectedVersionCommand = new AsyncRelayCommand(
            RestoreSelectedVersionAsync,
            () => CanRestoreSelectedVersion);
        RefreshDriveFilesCommand = new AsyncRelayCommand(LoadDriveFilesAsync);
        SelectedFile = LatestFiles.FirstOrDefault();
    }

    public StudentProjectSourceEnvironment Environment { get; }
    public string Title => Environment.Title;
    public ObservableCollection<StudentProjectFileVersion> FileVersions => Environment.FileVersions;
    public ObservableCollection<StudentProjectSourceChange> Changes => Environment.Changes;
    public ObservableCollection<StudentProjectSourceHistoryEntry> History => Environment.History;
    public ObservableCollection<string> Logs => Environment.Logs;
    public IEnumerable<StudentProjectFileVersion> LatestFiles =>
        FileVersions.Where(file => !file.IsHidden)
            .OrderByDescending(file => file.UploadedAt)
            .ToArray();
    public bool IsChangesSelected => _selectedSourceTab == "Changes";
    public bool IsHistorySelected => _selectedSourceTab == "History";
    public bool IsLogsSelected => _selectedSourceTab == "Logs";
    public bool IsFilesSelected => _selectedSourceTab == "Files";
    public bool IsSourcePathConfigured => !string.IsNullOrWhiteSpace(SourcePath);
    public bool IsGoogleDriveStorage => _storageType == "GoogleDrive";
    public bool HasCloneStatusMessage => !string.IsNullOrWhiteSpace(CloneStatusMessage);
    public bool CanRestoreSelectedVersion => SelectedFile?.IsHidden == true;

    public string SourcePath
    {
        get => _sourcePath;
        set
        {
            if (SetProperty(ref _sourcePath, value))
            {
                Environment.SourcePath = value;
                OnPropertyChanged(nameof(IsSourcePathConfigured));
                if (_storageType == "Local")
                    LoadStoredFiles();
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string PendingFileName
    {
        get => _pendingFileName;
        private set => SetProperty(ref _pendingFileName, value);
    }

    public string TargetPath
    {
        get => _targetPath;
        set => SetProperty(ref _targetPath, value);
    }

    public string PendingContent
    {
        get => _pendingContent;
        set => SetProperty(ref _pendingContent, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string CloneStatusMessage
    {
        get => _cloneStatusMessage;
        private set
        {
            if (SetProperty(ref _cloneStatusMessage, value))
                OnPropertyChanged(nameof(HasCloneStatusMessage));
        }
    }

    public StudentProjectFileVersion? SelectedFile
    {
        get => _selectedFile;
        set
        {
            if (SetProperty(ref _selectedFile, value))
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
    }

    public StudentProjectSourceChange? SelectedChange
    {
        get => _selectedChange;
        set => SetProperty(ref _selectedChange, value);
    }

    public StudentProjectSourceHistoryEntry? SelectedHistoryEntry
    {
        get => _selectedHistoryEntry;
        set => SetProperty(ref _selectedHistoryEntry, value);
    }

    public RelayCommand SelectSourceTabCommand { get; }
    public RelayCommand SelectFileCommand { get; }
    public AsyncRelayCommand ChooseSourcePathCommand { get; }
    public AsyncRelayCommand CloneSourceCommand { get; }
    public RelayCommand StageSelectedFileCommand { get; }
    public AsyncRelayCommand SaveVersionCommand { get; }
    public AsyncRelayCommand RestoreSelectedVersionCommand { get; }
    public AsyncRelayCommand RefreshDriveFilesCommand { get; }

    internal async Task ConfigureGoogleDriveAsync()
    {
        _storageType = "GoogleDrive";
        Environment.StorageType = _storageType;
        OnPropertyChanged(nameof(IsGoogleDriveStorage));
        await EnsureDriveFilesLoadedAsync();
    }

    private async Task LoadDriveFilesAsync()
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

    private async Task EnsureDriveFilesLoadedAsync()
    {
        var storedFiles = await new GoogleDriveProjectFileStorage(
                "students", _projectId, Environment.Key, projectName: _projectName)
            .LoadVersionsAsync();
        ReplaceFileVersions(storedFiles);
        StatusMessage = $"Đã đồng bộ {LatestFiles.Count()} tệp từ Google Drive.";
    }

    public async Task<bool> SavePromotedFileAsync(StudentProjectFileVersion file, string sourceEnvironmentTitle)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceEnvironmentTitle);
        if (_storageType == "Local" && !IsSourcePathConfigured)
        {
            StatusMessage = "Vui lòng chọn thư mục mã nguồn đích trước khi đẩy tệp.";
            return false;
        }

        PendingFileName = file.FileName;
        TargetPath = file.TargetPath;
        PendingContent = file.Content;
        Description = $"Đẩy từ {sourceEnvironmentTitle} · {file.Version}";
        await SaveVersionAsync();
        return _lastSaveSucceeded;
    }

    private void SelectFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = $"Chọn tệp cho {Title}",
            Filter = "Tệp mã nguồn và văn bản|*.cs;*.xaml;*.json;*.xml;*.js;*.ts;*.tsx;*.jsx;*.py;*.java;*.go;*.rs;*.sql;*.md;*.txt;*.yml;*.yaml;*.html;*.css|Tất cả tệp (*.*)|*.*"
        };
        if (dialog.ShowDialog() != true)
            return;

        PendingFileName = string.Empty;
        TargetPath = string.Empty;
        PendingContent = string.Empty;
        Description = string.Empty;
        try
        {
            var fileInfo = new FileInfo(dialog.FileName);
            if (fileInfo.Length > LocalProjectFileStorage.MaximumContentSizeBytes)
            {
                StatusMessage = $"{fileInfo.Name}: vượt quá giới hạn 1 MB.";
                return;
            }

            PendingContent = File.ReadAllText(fileInfo.FullName, new UTF8Encoding(false, true));
            PendingFileName = fileInfo.Name;
            TargetPath = fileInfo.Name;
            Description = $"Tải lên {fileInfo.Name}";
            SelectSourceTab("Files");
            StatusMessage = $"Đã nạp {fileInfo.Name} vào bản nháp.";
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            StatusMessage = $"Không thể đọc tệp: {exception.Message}";
        }
    }

    private async Task ChooseSourcePathAsync()
    {
        var dialog = new OpenFolderDialog
        {
            Title = $"Chọn thư mục mã nguồn cho {Title}"
        };
        if (Directory.Exists(SourcePath))
            dialog.InitialDirectory = SourcePath;
        if (dialog.ShowDialog() == true)
        {
            var sourcePath = Path.GetFullPath(dialog.FolderName);
            SourcePath = sourcePath;
            try
            {
                await GoogleDriveStorage.Shared.ValidateConnectionAsync();
                if (await GoogleDriveStorage.Shared.IsProjectNameInUseAsync(
                        "students", _projectName, _projectId))
                {
                    StatusMessage = $"Tên dự án “{_projectName}” đã được sử dụng trên Google Drive.";
                    return;
                }

                var storage = new GoogleDriveProjectFileStorage(
                    "students", _projectId, Environment.Key, projectName: _projectName);
                var result = await storage.ImportLocalDirectoryAsync(sourcePath, _uploaderName);
                _storageType = "GoogleDrive";
                Environment.StorageType = _storageType;
                OnPropertyChanged(nameof(IsGoogleDriveStorage));
                await LoadDriveVersionsAsync();
                StatusMessage = result.SkippedFileCount == 0
                    ? $"Đã tạo thư mục dự án trên Drive và tải {result.UploadedFileCount} tệp mã nguồn lên."
                    : $"Đã tải {result.UploadedFileCount} tệp lên Drive; bỏ qua {result.SkippedFileCount} tệp: {string.Join("; ", result.SkippedFiles.Take(3))}" +
                      (result.SkippedFileCount > 3 ? $" và {result.SkippedFileCount - 3} tệp khác." : ".");
            }
            catch (Exception exception) when (
                exception is Google.GoogleApiException or HttpRequestException or
                    IOException or InvalidOperationException or ArgumentException or
                    JsonException or TaskCanceledException)
            {
                StatusMessage = $"Không thể khởi tạo mã nguồn trên Google Drive: {exception.Message}";
            }
        }
    }

    private async Task CloneSourceAsync()
    {
        if (!IsSourcePathConfigured)
        {
            var dialog = new OpenFolderDialog
            {
                Title = $"Chọn thư mục clone mã nguồn cho {Title}"
            };
            if (dialog.ShowDialog() != true)
                return;
            SourcePath = dialog.FolderName;
        }

        try
        {
            var versions = _storageType == "GoogleDrive"
                ? await new GoogleDriveProjectFileStorage(
                        "students", _projectId, Environment.Key, projectName: _projectName)
                    .LoadVersionsAsync()
                : new LocalProjectFileStorage(SourcePath).LoadVersions();
            var count = await ProjectFileCloneUtility.CloneLatestFilesAsync(versions, SourcePath);
            CloneStatusMessage = $"Đã clone {count} tệp mới nhất vào {SourcePath}.";
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or IOException or
                UnauthorizedAccessException or InvalidOperationException or ArgumentException or
                JsonException or TaskCanceledException)
        {
            CloneStatusMessage = $"Không thể clone mã nguồn: {exception.Message}";
        }
    }

    private async Task LoadDriveVersionsAsync()
    {
        var storedFiles = await new GoogleDriveProjectFileStorage(
                "students", _projectId, Environment.Key, projectName: _projectName)
            .LoadVersionsAsync();
        ReplaceFileVersions(storedFiles);
    }

    private void ReplaceFileVersions(IReadOnlyList<LocalStoredProjectFileVersion> storedFiles)
    {
        FileVersions.Clear();
        foreach (var file in storedFiles)
            FileVersions.Add(ToStudentFileVersion(file));
        OnPropertyChanged(nameof(LatestFiles));
        SelectedFile = LatestFiles.FirstOrDefault();
    }

    private void StageSelectedFile()
    {
        if (SelectedFile is not { } selectedFile)
            throw new InvalidOperationException("Chưa chọn tệp để tạo phiên bản mới.");

        PendingFileName = selectedFile.FileName;
        TargetPath = selectedFile.TargetPath;
        PendingContent = selectedFile.Content;
        Description = $"Cập nhật nội dung {selectedFile.FileName}";
        SelectSourceTab("Files");
        StatusMessage = $"Đã tạo bản nháp cập nhật cho {selectedFile.FileName}.";
    }

    private Task SaveVersionAsync() => SaveVersionCoreAsync(null, null);

    private async Task RestoreSelectedVersionAsync()
    {
        if (SelectedFile is not { IsHidden: true } source)
        {
            StatusMessage = "Chọn một phiên bản cũ để khôi phục.";
            return;
        }
        if (string.IsNullOrWhiteSpace(source.StorageObjectId))
        {
            StatusMessage = "Không xác định được mã phiên bản cần khôi phục.";
            return;
        }

        PendingFileName = source.FileName;
        TargetPath = source.TargetPath;
        PendingContent = source.Content;
        Description = $"Khôi phục từ phiên bản {source.Version}";
        SelectSourceTab("Files");
        await SaveVersionCoreAsync(source.Version, source.StorageObjectId);
    }

    private async Task SaveVersionCoreAsync(
        string? restoringFromVersion,
        string? restoreStorageObjectId)
    {
        _lastSaveSucceeded = false;
        if (_storageType == "Local" && string.IsNullOrWhiteSpace(SourcePath))
        {
            StatusMessage = "Vui lòng chọn thư mục mã nguồn trước khi lưu phiên bản.";
            return;
        }
        if (string.IsNullOrWhiteSpace(PendingFileName))
        {
            StatusMessage = "Vui lòng chọn tệp trước khi lưu phiên bản.";
            return;
        }

        string targetPath;
        try
        {
            targetPath = NormalizeTargetPath(TargetPath);
        }
        catch (ArgumentException exception)
        {
            StatusMessage = exception.Message;
            return;
        }

        if (Encoding.UTF8.GetByteCount(PendingContent) > LocalProjectFileStorage.MaximumContentSizeBytes)
        {
            StatusMessage = "Nội dung sau khi chỉnh sửa vượt quá giới hạn 1 MB.";
            return;
        }

        if (_storageType == "GoogleDrive")
        {
            try
            {
                await LoadDriveVersionsAsync();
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

        var uploadedAt = DateTime.Now;
        var fileName = Path.GetFileName(targetPath);
        var description = restoringFromVersion is null
            ? string.IsNullOrWhiteSpace(Description)
                ? $"Tải lên {fileName}"
                : Description.Trim()
            : $"Khôi phục từ phiên bản {restoringFromVersion}";
        StudentProjectFileVersion version;
        try
        {
            LocalStoredProjectFileVersion storedVersion;
            if (_storageType == "GoogleDrive")
            {
                var storage = new GoogleDriveProjectFileStorage(
                    "students", _projectId, Environment.Key, projectName: _projectName);
                storedVersion = restoringFromVersion is null
                    ? await storage.SaveVersionAsync(
                        targetPath, _uploaderName, description, uploadedAt, PendingContent)
                    : await storage.RestoreVersionAsync(
                        restoreStorageObjectId ?? throw new InvalidOperationException(
                            "Không xác định được mã phiên bản cần khôi phục."),
                        _uploaderName,
                        uploadedAt);
            }
            else
            {
                var storage = new LocalProjectFileStorage(SourcePath);
                storedVersion = restoringFromVersion is null
                    ? await storage.SaveVersionAsync(
                        targetPath, $"v{nextVersion}", _uploaderName, description, uploadedAt, PendingContent)
                    : await storage.RestoreVersionAsync(
                        restoreStorageObjectId ?? throw new InvalidOperationException(
                            "Không xác định được mã phiên bản cần khôi phục."),
                        _uploaderName,
                        uploadedAt);
            }
            version = ToStudentFileVersion(storedVersion);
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
        SelectedFile = version;
        AddChangeEntry(targetPath, previousLatestFile?.Content, PendingContent, uploadedAt, version);
        PendingFileName = string.Empty;
        TargetPath = string.Empty;
        PendingContent = string.Empty;
        Description = string.Empty;
        var destination = _storageType == "GoogleDrive" ? "Google Drive" : "kho file local";
        StatusMessage = restoringFromVersion is null
            ? _storageType == "GoogleDrive"
                ? $"Đã tải {fileName} ({version.Version}) lên {destination}. Phiên bản cũ được giữ lại."
                : $"Đã lưu {fileName} ({version.Version}) vào {destination}. Phiên bản cũ được giữ lại."
            : $"Đã khôi phục {fileName} từ {restoringFromVersion} thành {version.Version} trong {destination}.";
        _lastSaveSucceeded = true;
    }

    private void LoadStoredFiles()
    {
        if (string.IsNullOrWhiteSpace(SourcePath))
            return;

        try
        {
            var storedFiles = new LocalProjectFileStorage(SourcePath).LoadVersions();
            FileVersions.Clear();
            foreach (var file in storedFiles)
                FileVersions.Add(ToStudentFileVersion(file));

            OnPropertyChanged(nameof(LatestFiles));
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
                CryptographicException or JsonException or ArgumentException)
        {
            StatusMessage = $"Không thể đọc kho file local: {exception.Message}";
        }
    }

    private static StudentProjectFileVersion ToStudentFileVersion(LocalStoredProjectFileVersion file) =>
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

    private void SelectSourceTab(object? parameter)
    {
        if (parameter is not string tab || tab is not ("Changes" or "History" or "Logs" or "Files"))
            throw new ArgumentException("Danh mục mã nguồn không hợp lệ.", nameof(parameter));

        _selectedSourceTab = tab;
        OnPropertyChanged(nameof(IsChangesSelected));
        OnPropertyChanged(nameof(IsHistorySelected));
        OnPropertyChanged(nameof(IsLogsSelected));
        OnPropertyChanged(nameof(IsFilesSelected));
    }

    private void AddChangeEntry(
        string targetPath,
        string? previousContent,
        string currentContent,
        DateTime uploadedAt,
        StudentProjectFileVersion version)
    {
        var oldLines = string.IsNullOrEmpty(previousContent) ? Array.Empty<string>() : previousContent.Split('\n');
        var newLines = string.IsNullOrEmpty(currentContent) ? Array.Empty<string>() : currentContent.Split('\n');
        var summary = new List<string>();
        var lineCount = Math.Max(oldLines.Length, newLines.Length);
        var added = 0;
        var removed = 0;
        for (var index = 0; index < lineCount; index++)
        {
            var oldLine = index < oldLines.Length ? oldLines[index].TrimEnd('\r') : null;
            var newLine = index < newLines.Length ? newLines[index].TrimEnd('\r') : null;
            if (string.Equals(oldLine, newLine, StringComparison.Ordinal))
                continue;
            if (oldLine is not null)
            {
                removed++;
                summary.Add($"- {oldLine}");
            }
            if (newLine is not null)
            {
                added++;
                summary.Add($"+ {newLine}");
            }
        }

        Changes.Insert(0, new(
            targetPath,
            previousContent is null ? "Added" : "Modified",
            added,
            removed,
            summary));
        SelectedChange = Changes[0];
        var note = $"{version.UploadedBy} tải lên {version.FileName} · {version.Version} · {version.Description}";
        var historyEntry = new StudentProjectSourceHistoryEntry(
            version.UploadedBy, note, $"{uploadedAt:HH:mm} hôm nay", 1);
        History.Insert(0, historyEntry);
        SelectedHistoryEntry = historyEntry;
        Logs.Insert(0, $"[{uploadedAt:HH:mm:ss}] [UPLOAD] {targetPath} | {version.Version} | {version.UploadedBy}");
    }

    private static string NormalizeTargetPath(string targetPath)
    {
        var normalizedPath = targetPath.Trim().Replace('\\', '/');
        if (normalizedPath.Length == 0 ||
            Path.IsPathRooted(normalizedPath) ||
            normalizedPath.Contains(':') ||
            normalizedPath.Split('/').Any(segment => segment is "" or "." or ".."))
            throw new ArgumentException("Đường dẫn tệp phải là đường dẫn tương đối hợp lệ bên trong mã nguồn.");

        return normalizedPath;
    }
}
