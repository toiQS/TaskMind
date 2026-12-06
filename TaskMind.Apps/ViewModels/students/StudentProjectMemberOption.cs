using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Net.Mail;
using System.Windows.Input;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Schools;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentProjectMemberOption : ViewModelBase
{
    private bool _isSelected;

    public StudentProjectMemberOption(string studentCode, string name, bool isLeader)
    {
        StudentCode = studentCode;
        Name = name;
        IsLeader = isLeader;
        _isSelected = isLeader;
    }

    public string StudentCode { get; }
    public string Name { get; }
    public bool IsLeader { get; }
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (IsLeader && !value)
                return;
            SetProperty(ref _isSelected, value);
        }
    }
}

