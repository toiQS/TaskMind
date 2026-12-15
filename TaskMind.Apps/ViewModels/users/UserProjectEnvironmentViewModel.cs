using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserProjectEnvironmentViewModel : ViewModelBase
{
    private readonly string _uploaderName;
    private readonly UserProjectEnvironment _environment;
    private readonly Guid _projectId;
    private readonly string _projectName;
    private readonly TaskMindApiClient _apiClient = TaskMindApiClient.Shared;
    private string? _storageType;
    private UserProjectChange? _selectedChange;
    private UserProjectHistoryEntry? _selectedHistoryEntry;
    private UserProjectFileVersion? _selectedUploadedFile;
    private UserPendingUploadFileViewModel? _selectedPendingUploadFile;
    private string _selectedSourceTab = "Changes";
    private string _sourcePath;
    private string _updateNote = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isSelected;
    private bool _isStorageConfigured;

    public UserProjectEnvironmentViewModel(
        UserProjectEnvironment environment,
        string uploaderName,
        Guid projectId,
        string projectName,
        string? storageType = null,
        string? storageRoot = null)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentException.ThrowIfNullOrWhiteSpace(uploaderName);
        _environment = environment;
        _uploaderName = uploaderName;
        _projectId = projectId;
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        _projectName = projectName;
        _storageType = storageType;
        Changes = new ObservableCollection<UserProjectChange>(environment.Changes);
        History = new ObservableCollection<UserProjectHistoryEntry>(environment.History);
        Logs = new ObservableCollection<string>(environment.Logs);
        FileVersions = [];
        PendingUploadFiles = [];
        _isStorageConfigured = storageType is "Local" or "GoogleDrive";
        _sourcePath = ResolveSourcePath(environment, storageType, storageRoot);
        if (_storageType == "Local" && !string.IsNullOrWhiteSpace(_sourcePath))
            LoadStoredFiles();

        _selectedChange = Changes.FirstOrDefault();
        _selectedHistoryEntry = History.FirstOrDefault();
        SelectSourceTabCommand = new RelayCommand(SelectSourceTab);
        SaveNoteCommand = new RelayCommand(_ => SaveNote());
        SelectUploadFilesCommand = new RelayCommand(_ => SelectUploadFiles());
        UploadSelectedFileCommand = new AsyncRelayCommand(UploadSelectedFileAsync);
        StageLatestFileCommand = new RelayCommand(_ => StageLatestFileForUpdate(), _ => SelectedUploadedFile is not null);
        RestoreSelectedVersionCommand = new AsyncRelayCommand(
            RestoreSelectedVersionAsync,
            () => CanRestoreSelectedVersion);
        RefreshDriveFilesCommand = new AsyncRelayCommand(LoadDriveFilesAsync);
    }

    public ObservableCollection<UserProjectChange> Changes { get; }
    public ObservableCollection<UserProjectHistoryEntry> History { get; }
    public ObservableCollection<string> Logs { get; }
    public ObservableCollection<UserProjectFileVersion> FileVersions { get; }
    public ObservableCollection<UserPendingUploadFileViewModel> PendingUploadFiles { get; }
    public string Key => _environment.Key;
    public string Title => _environment.Title;
    public string UploaderName => _uploaderName;
    public IEnumerable<UserProjectFileVersion> LatestFiles =>
        FileVersions.Where(file => !file.IsHidden)
            .OrderByDescending(file => file.UploadedAt)
            .ToArray();
    public bool HasSelectedPendingUploadFile => SelectedPendingUploadFile is not null;
    public bool HasSelectedUploadedFile => SelectedUploadedFile is not null;
    public bool CanRestoreSelectedVersion => IsStorageConfigured && SelectedUploadedFile?.IsHidden == true;
    public bool HasNoSelectedFile => !HasSelectedPendingUploadFile && !HasSelectedUploadedFile;
    public bool IsStorageConfigured => _isStorageConfigured;
    public bool IsGoogleDriveStorage => _storageType == "GoogleDrive";
    public IReadOnlyList<UserProjectDiffLine> SelectedDiffLines =>
        SelectedChange?.DiffLines ?? Array.Empty<UserProjectDiffLine>();

    public string SourcePath
    {
        get => _sourcePath;
        private set => SetProperty(ref _sourcePath, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        private set => SetProperty(ref _isSelected, value);
    }

    public UserProjectChange? SelectedChange
    {
        get => _selectedChange;
        set
        {
            if (SetProperty(ref _selectedChange, value))
                OnPropertyChanged(nameof(SelectedDiffLines));
        }
    }

    public UserProjectHistoryEntry? SelectedHistoryEntry
    {
        get => _selectedHistoryEntry;
        set => SetProperty(ref _selectedHistoryEntry, value);
    }

    public string SelectedSourceTab
    {
        get => _selectedSourceTab;
        private set
        {
            if (!SetProperty(ref _selectedSourceTab, value))
                return;

            OnPropertyChanged(nameof(IsChangesSelected));
            OnPropertyChanged(nameof(IsHistorySelected));
            OnPropertyChanged(nameof(IsLogsSelected));
            OnPropertyChanged(nameof(IsFilesSelected));
        }
    }

    public bool IsChangesSelected => SelectedSourceTab == "Changes";
    public bool IsHistorySelected => SelectedSourceTab == "History";
    public bool IsLogsSelected => SelectedSourceTab == "Logs";
    public bool IsFilesSelected => SelectedSourceTab == "Files";

    public UserPendingUploadFileViewModel? SelectedPendingUploadFile
    {
        get => _selectedPendingUploadFile;
        set
        {
            if (!SetProperty(ref _selectedPendingUploadFile, value))
                return;

            OnPropertyChanged(nameof(HasSelectedPendingUploadFile));
            OnPropertyChanged(nameof(HasNoSelectedFile));
            if (value is not null)
                SelectedUploadedFile = null;
        }
    }

    public UserProjectFileVersion? SelectedUploadedFile
    {
        get => _selectedUploadedFile;
        set
        {
            if (!SetProperty(ref _selectedUploadedFile, value))
                return;

            OnPropertyChanged(nameof(HasSelectedUploadedFile));
            OnPropertyChanged(nameof(HasNoSelectedFile));
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            if (value is not null)
                SelectedPendingUploadFile = null;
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
    public RelayCommand SelectUploadFilesCommand { get; }
    public AsyncRelayCommand UploadSelectedFileCommand { get; }
    public RelayCommand StageLatestFileCommand { get; }
    public AsyncRelayCommand RestoreSelectedVersionCommand { get; }
    public AsyncRelayCommand RefreshDriveFilesCommand { get; }

    internal void SetSelected(bool isSelected) => IsSelected = isSelected;

    internal void ConfigureStorage(Guid projectId, string storageType, string? storageRoot)
    {
        _storageType = storageType;
        _isStorageConfigured = storageType is "Local" or "GoogleDrive";
        OnPropertyChanged(nameof(IsStorageConfigured));
        OnPropertyChanged(nameof(IsGoogleDriveStorage));
        SourcePath = ResolveSourcePath(_environment, storageType, storageRoot);
    }

    internal void ReloadStoredFiles()
    {
        if (_storageType == "Local" && !string.IsNullOrWhiteSpace(SourcePath))
            LoadStoredFiles();
    }

    internal Task LoadDriveFilesAsync() => LoadDriveFilesCoreAsync();

    internal async Task<int> CloneFromDriveAsync(string destinationPath, CancellationToken cancellationToken = default)
    {
        if (_storageType != "GoogleDrive")
            throw new InvalidOperationException("Môi trường chưa được cấu hình với Google Drive.");

        var storage = new GoogleDriveProjectFileStorage(
            "users", _projectId, Key, projectName: _projectName);
        var count = await storage.CloneLatestFilesAsync(destinationPath, cancellationToken);
        SourcePath = destinationPath;
        StatusMessage = $"Đã clone {count} tệp mới nhất từ Google Drive vào {destinationPath}.";
        return count;
    }

    private async Task LoadDriveFilesCoreAsync()
    {
        if (_storageType != "GoogleDrive")
            return;

        try
        {
            await EnsureDriveFilesLoadedAsync();
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or JsonException or TaskCanceledException or TaskMindApiException)
        {
            StatusMessage = $"Không thể tải danh sách file từ Google Drive: {exception.Message}";
        }
    }

    internal async Task EnsureDriveFilesLoadedAsync()
    {
        await SyncStoredFileVersionsAsync();
        StatusMessage = $"Đã đồng bộ {LatestFiles.Count()} tệp từ Google Drive.";
    }

    internal async Task SyncStoredFileVersionsAsync()
    {
        IReadOnlyList<LocalStoredProjectFileVersion> storedFiles = _storageType switch
        {
            "GoogleDrive" => await new GoogleDriveProjectFileStorage(
                "users", _projectId, Key, projectName: _projectName).LoadVersionsAsync(),
            "Local" when !string.IsNullOrWhiteSpace(SourcePath) =>
                new LocalProjectFileStorage(SourcePath).LoadVersions(),
            _ => []
        };

        var remoteVersions = await _apiClient.ListStorageFileVersionsAsync(_projectId, Key);
        var recordedObjectRefs = new HashSet<string>(StringComparer.Ordinal);
        foreach (var remoteVersion in remoteVersions)
        {
            if (!string.IsNullOrWhiteSpace(remoteVersion.StorageObjectId))
                recordedObjectRefs.Add(remoteVersion.StorageObjectId);
        }
        foreach (var storedFile in storedFiles
                     .OrderBy(file => file.TargetPath, StringComparer.OrdinalIgnoreCase)
                     .ThenBy(file => GetVersionNumber(file.Version))
                     .ThenBy(file => file.UploadedAt))
        {
            var objectRef = storedFile.StorageObjectId ?? storedFile.GoogleDriveFileId;
            if (string.IsNullOrWhiteSpace(objectRef))
                throw new TaskMindApiException($"Không có mã đối tượng lưu trữ cho {storedFile.TargetPath}.");
            if (recordedObjectRefs.Contains(objectRef))
                continue;

            await _apiClient.SaveStorageFileVersionAsync(
                _projectId,
                Key,
                storedFile.TargetPath,
                objectRef,
                storedFile.Version,
                storedFile.Description);
            recordedObjectRefs.Add(objectRef);
        }

        remoteVersions = await _apiClient.ListStorageFileVersionsAsync(_projectId, Key);
        var remoteByObjectRef = new Dictionary<string, TaskMindApiClient.StorageFileVersionResponse>(
            StringComparer.Ordinal);
        foreach (var remoteVersion in remoteVersions)
        {
            if (!string.IsNullOrWhiteSpace(remoteVersion.StorageObjectId))
                remoteByObjectRef.Add(remoteVersion.StorageObjectId, remoteVersion);
        }
        var storedObjectRefs = storedFiles
            .Select(file => file.StorageObjectId ?? file.GoogleDriveFileId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .ToHashSet(StringComparer.Ordinal);
        var missingStoredContent = remoteByObjectRef.Keys
            .FirstOrDefault(objectRef => !storedObjectRefs.Contains(objectRef));
        if (missingStoredContent is not null)
            throw new TaskMindApiException(
                "API có metadata cho file không có trong kho lưu trữ đã cấu hình.");

        var mergedFiles = storedFiles.Select(storedFile =>
        {
            var objectRef = storedFile.StorageObjectId ?? storedFile.GoogleDriveFileId;
            if (string.IsNullOrWhiteSpace(objectRef) ||
                !remoteByObjectRef.TryGetValue(objectRef, out var remote))
                return storedFile;

            return storedFile with
            {
                Version = remote.Version,
                UploadedBy = remote.UploadedBy ?? storedFile.UploadedBy,
                Description = remote.Description,
                UploadedAt = remote.UploadedAt,
                IsHidden = remote.IsHidden,
                GoogleDriveFileId = remote.GoogleDriveFileId,
                StorageObjectId = remote.StorageObjectId
            };
        }).ToArray();
        ReplaceFileVersions(mergedFiles);
    }

    internal async Task<string?> SavePromotedFileAsync(
        UserProjectFileVersion sourceFile,
        string sourceEnvironmentTitle)
    {
        ArgumentNullException.ThrowIfNull(sourceFile);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceEnvironmentTitle);

        if (!IsStorageConfigured ||
            (_storageType == "Local" && string.IsNullOrWhiteSpace(SourcePath)))
            return $"Chưa cấu hình nơi lưu trữ cho môi trường {Title}.";

        string targetPath;
        try
        {
            targetPath = NormalizeTargetPath(sourceFile.TargetPath);
        }
        catch (ArgumentException exception)
        {
            return exception.Message;
        }

        if (Encoding.UTF8.GetByteCount(sourceFile.Content) > LocalProjectFileStorage.MaximumContentSizeBytes)
            return "Nội dung file vượt quá giới hạn 1 MB.";

        try
        {
            await SyncStoredFileVersionsAsync();
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or JsonException or TaskCanceledException or TaskMindApiException)
        {
            return $"Không thể đồng bộ lịch sử file trước khi đẩy file: {exception.Message}";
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
        var description = $"Đẩy từ {sourceEnvironmentTitle} · {sourceFile.Version}";

        UserProjectFileVersion version;
        LocalStoredProjectFileVersion? storedVersion = null;
        try
        {
            storedVersion = _storageType == "GoogleDrive"
                ? await new GoogleDriveProjectFileStorage(
                        "users", _projectId, Key, projectName: _projectName)
                    .SaveVersionAsync(targetPath, UploaderName, description, uploadedAt, sourceFile.Content)
                : await new LocalProjectFileStorage(SourcePath).SaveVersionAsync(
                    targetPath,
                    $"v{nextVersion}",
                    UploaderName,
                    description,
                    uploadedAt,
                    sourceFile.Content);
            await _apiClient.SaveStorageFileVersionAsync(
                _projectId,
                Key,
                targetPath,
                storedVersion.StorageObjectId ?? storedVersion.GoogleDriveFileId ??
                throw new InvalidOperationException("Kho lưu trữ không trả về mã đối tượng file."),
                storedVersion.Version,
                description);
            version = ToUserFileVersion(storedVersion);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
                CryptographicException or JsonException or ArgumentException or
                InvalidOperationException or Google.GoogleApiException or
                HttpRequestException or TaskCanceledException or TaskMindApiException)
        {
            return storedVersion is null
                ? $"Không thể đẩy {fileName} lên {Title}: {exception.Message}"
                : $"{fileName} đã được lưu vào storage nhưng metadata chưa đồng bộ với API: {exception.Message} Mở lại chi tiết dự án để đồng bộ lại.";
        }

        for (var index = 0; index < FileVersions.Count; index++)
        {
            if (string.Equals(FileVersions[index].TargetPath, targetPath, StringComparison.OrdinalIgnoreCase))
                FileVersions[index] = FileVersions[index] with { IsHidden = true };
        }

        FileVersions.Insert(0, version);
        OnPropertyChanged(nameof(LatestFiles));
        SelectedUploadedFile = version;

        var diffLines = CreateDiffLines(previousLatestFile?.Content, sourceFile.Content);
        Changes.Insert(0, new(
            targetPath,
            previousLatestFile is null ? "Added" : "Modified",
            diffLines.Count(line => line.Kind == "addition"),
            diffLines.Count(line => line.Kind == "deletion"),
            diffLines));
        SelectedChange = Changes[0];

        var message = $"{UploaderName} đẩy {fileName} từ {sourceEnvironmentTitle} lên {Title} · {version.Version}";
        History.Insert(0, new(UploaderName, message, $"{uploadedAt:HH:mm} hôm nay", 1));
        Logs.Insert(0, $"[{uploadedAt:HH:mm:ss}] [PROMOTE] {targetPath} | {version.Version} | {sourceEnvironmentTitle} → {Title}");
        StatusMessage = _storageType == "GoogleDrive"
            ? $"Đã đẩy {fileName} ({version.Version}) lên Google Drive · {Title}."
            : $"Đã đẩy {fileName} ({version.Version}) lên môi trường {Title}.";
        return null;
    }

    private void SelectSourceTab(object? parameter)
    {
        if (parameter is not string tab || tab is not ("Changes" or "History" or "Logs" or "Files"))
            throw new ArgumentException("Danh mục mã nguồn không hợp lệ.", nameof(parameter));

        SelectedSourceTab = tab;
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
                var pendingFile = new UserPendingUploadFileViewModel(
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

        StatusMessage = errors.Count == 0
            ? $"Đã thêm {stagedCount} tệp vào danh sách chờ tải lên."
            : stagedCount == 0
                ? $"Không thể thêm tệp: {string.Join(" ", errors)}"
                : $"Đã thêm {stagedCount} tệp; một số tệp không thể đọc: {string.Join(" ", errors)}";
    }

    private void StageLatestFileForUpdate()
    {
        if (SelectedUploadedFile is not { } latestFile)
            throw new InvalidOperationException("Chưa chọn tệp đã tải lên để tạo phiên bản mới.");

        var pendingFile = new UserPendingUploadFileViewModel(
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

        var pendingFile = new UserPendingUploadFileViewModel(
            source.TargetPath,
            source.FileName,
            source.Content,
            $"Khôi phục từ phiên bản {source.Version}",
            source.TargetPath);
        PendingUploadFiles.Add(pendingFile);
        SelectedPendingUploadFile = pendingFile;
        if (string.IsNullOrWhiteSpace(source.StorageObjectId))
        {
            StatusMessage = "Không xác định được mã phiên bản cần khôi phục.";
            return;
        }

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

        try
        {
            await SyncStoredFileVersionsAsync();
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or JsonException or TaskCanceledException or TaskMindApiException)
        {
            StatusMessage = $"Không thể đồng bộ lịch sử file trước khi tải lên: {exception.Message}";
            return;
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

        UserProjectFileVersion version;
        LocalStoredProjectFileVersion? storedVersion = null;
        try
        {
            if (_storageType == "GoogleDrive")
            {
                var storage = new GoogleDriveProjectFileStorage(
                    "users", _projectId, Key, projectName: _projectName);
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
            await _apiClient.SaveStorageFileVersionAsync(
                _projectId,
                Key,
                targetPath,
                storedVersion.StorageObjectId ?? storedVersion.GoogleDriveFileId ??
                throw new InvalidOperationException("Kho lưu trữ không trả về mã đối tượng file."),
                storedVersion.Version,
                description);
            version = ToUserFileVersion(storedVersion);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
                CryptographicException or JsonException or ArgumentException or
                InvalidOperationException or Google.GoogleApiException or
                HttpRequestException or TaskCanceledException or TaskMindApiException)
        {
            StatusMessage = storedVersion is null
                ? $"Không thể lưu {fileName}: {exception.Message}"
                : $"{fileName} đã được lưu vào storage nhưng metadata chưa đồng bộ với API: {exception.Message} Mở lại chi tiết dự án để đồng bộ lại.";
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
                FileVersions.Add(ToUserFileVersion(file));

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
            FileVersions.Add(ToUserFileVersion(file));
        OnPropertyChanged(nameof(LatestFiles));
        SelectedUploadedFile = LatestFiles.FirstOrDefault();
    }

    private static UserProjectFileVersion ToUserFileVersion(LocalStoredProjectFileVersion file) =>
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

    private static IReadOnlyList<UserProjectDiffLine> CreateDiffLines(string? previousContent, string currentContent)
    {
        var previousLines = string.IsNullOrEmpty(previousContent)
            ? Array.Empty<string>()
            : previousContent.Split('\n');
        var currentLines = string.IsNullOrEmpty(currentContent)
            ? Array.Empty<string>()
            : currentContent.Split('\n');
        var diffLines = new List<UserProjectDiffLine>();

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
        UserProjectEnvironment environment,
        string? storageType,
        string? storageRoot)
    {
        if (storageType is "Local" or "GoogleDrive" && !string.IsNullOrWhiteSpace(storageRoot))
            return Path.Combine(storageRoot, environment.Key);

        return environment.SourcePath;
    }

    private static string NormalizeTargetPath(string targetPath)
    {
        var normalizedPath = targetPath.Trim().Replace('\\', '/');
        if (normalizedPath.Length == 0 ||
            Path.IsPathRooted(normalizedPath) ||
            normalizedPath.Split('/').Any(segment => segment is "" or "." or ".."))
        {
            throw new ArgumentException("Đường dẫn tệp phải là đường dẫn tương đối hợp lệ bên trong mã nguồn.");
        }

        return normalizedPath;
    }

    private static int GetVersionNumber(string version) =>
        int.TryParse(version.TrimStart('v', 'V'), out var number) ? number : 0;
}
