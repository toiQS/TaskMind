using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserPendingUploadFileViewModel : ViewModelBase
{
    private string _targetPath;
    private string _content;
    private string _description;

    public UserPendingUploadFileViewModel(
        string sourcePath,
        string fileName,
        string content,
        string description,
        string? targetPath = null)
    {
        SourcePath = sourcePath;
        FileName = fileName;
        _content = content;
        _description = description;
        _targetPath = targetPath ?? fileName;
    }

    public string SourcePath { get; }
    public string FileName { get; }

    public string TargetPath
    {
        get => _targetPath;
        set => SetProperty(ref _targetPath, value);
    }

    public string Content
    {
        get => _content;
        set => SetProperty(ref _content, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }
}
