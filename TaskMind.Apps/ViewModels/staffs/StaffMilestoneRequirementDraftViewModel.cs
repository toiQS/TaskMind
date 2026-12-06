using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffMilestoneRequirementDraftViewModel : ViewModelBase
{
    private string _title;
    private int _weight;
    private bool _isCompleted;
    private string _assigneeName;

    public StaffMilestoneRequirementDraftViewModel(
        string id,
        string title,
        int weight,
        bool isCompleted,
        string assigneeName,
        IReadOnlyList<int> weightOptions,
        IReadOnlyList<string> assigneeOptions)
    {
        Id = id;
        _title = title;
        _weight = weight;
        _isCompleted = isCompleted;
        _assigneeName = assigneeName;
        WeightOptions = weightOptions;
        AssigneeOptions = assigneeOptions;
    }

    public string Id { get; }
    public IReadOnlyList<int> WeightOptions { get; }
    public IReadOnlyList<string> AssigneeOptions { get; }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public int Weight
    {
        get => _weight;
        set
        {
            if (value is < 1 or > 10)
                throw new ArgumentOutOfRangeException(nameof(value), "Trọng số yêu cầu phải từ 1 đến 10 điểm.");
            SetProperty(ref _weight, value);
        }
    }

    public bool IsCompleted
    {
        get => _isCompleted;
        set => SetProperty(ref _isCompleted, value);
    }

    public string AssigneeName
    {
        get => _assigneeName;
        set => SetProperty(ref _assigneeName, value);
    }
}

