using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentSectionItem : ViewModelBase
{
    private string _status;
    private string _actionText;
    private bool _isActionEnabled;
    private string _meta;

    public StudentSectionItem(
        string title,
        string detail,
        string status,
        string meta,
        string actionText = "",
        bool isActionEnabled = false,
        DateTimeOffset? actionAvailableAt = null,
        object? actionParameter = null,
        string department = "",
        string major = "")
    {
        Title = title;
        Detail = detail;
        _status = status;
        _meta = meta;
        _actionText = actionText;
        _isActionEnabled = isActionEnabled;
        ActionAvailableAt = actionAvailableAt;
        ActionParameter = actionParameter;
        Department = department;
        Major = major;
    }

    public string Title { get; }
    public string Detail { get; }
    public string Meta
    {
        get => _meta;
        set => SetProperty(ref _meta, value);
    }
    public DateTimeOffset? ActionAvailableAt { get; }
    public object? ActionParameter { get; }
    public string Department { get; }
    public string Major { get; }
    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }
    public string ActionText
    {
        get => _actionText;
        set => SetProperty(ref _actionText, value);
    }
    public bool IsActionEnabled
    {
        get => _isActionEnabled;
        set => SetProperty(ref _isActionEnabled, value);
    }
}

