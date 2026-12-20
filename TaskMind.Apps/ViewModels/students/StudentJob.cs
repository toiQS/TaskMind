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

public sealed class StudentJob(
    string title,
    string company,
    string department,
    string major,
    string jobType,
    string location,
    string description,
    string requirements,
    string deadline,
    bool isEligible = true,
    Guid? id = null) : ViewModelBase
{
    private bool _isApplied;

    public Guid? Id { get; } = id;
    public string Title { get; } = title;
    public string Company { get; } = company;
    public string Department { get; } = department;
    public string Major { get; } = major;
    public string JobType { get; } = jobType;
    public string Location { get; } = location;
    public string Description { get; } = description;
    public string Requirements { get; } = requirements;
    public string Deadline { get; } = deadline;
    public bool IsEligible { get; } = isEligible;
    public string EligibilityStatus => IsEligible ? "Đủ điều kiện ứng tuyển" : "Chưa đáp ứng điều kiện";
    public bool IsApplied
    {
        get => _isApplied;
        set
        {
            if (SetProperty(ref _isApplied, value))
                OnPropertyChanged(nameof(ApplyLabel));
        }
    }
    public string ApplyLabel => IsApplied ? "Đã ứng tuyển" : "Ứng tuyển";
}

