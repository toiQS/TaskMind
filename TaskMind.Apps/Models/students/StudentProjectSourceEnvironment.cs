using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Students;

public sealed class StudentProjectSourceEnvironment(
    string key,
    string title,
    string sourcePath)
{
    public string Key { get; } = key;
    public string Title { get; } = title;
    public string SourcePath { get; set; } = sourcePath;
    public string StorageType { get; set; } = "Local";
    public ObservableCollection<StudentProjectFileVersion> FileVersions { get; } = [];
    public ObservableCollection<StudentProjectSourceChange> Changes { get; } = [];
    public ObservableCollection<StudentProjectSourceHistoryEntry> History { get; } = [];
    public ObservableCollection<string> Logs { get; } = [];
}

public sealed record StudentProjectSourceChange(
    string TargetPath,
    string ChangeType,
    int AddedLines,
    int RemovedLines,
    IReadOnlyList<string> Summary);

public sealed record StudentProjectSourceHistoryEntry(
    string Author,
    string Message,
    string TimeLabel,
    int ChangeCount);
