using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffPendingUploadFileViewModel : ViewModelBase
{
    private string _targetPath;
    private string _content;
    private string _description;

    public StaffPendingUploadFileViewModel(
        string localPath,
        string fileName,
        string content,
        string description,
        string? targetPath = null)
    {
        LocalPath = localPath;
        FileName = fileName;
        _content = content;
        _description = description;
        _targetPath = targetPath ?? fileName;
    }

    public string LocalPath { get; }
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
