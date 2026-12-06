using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class ProjectMemberAssignmentOption : ViewModelBase
{
    private bool _isSelected;
    private string _role;

    public ProjectMemberAssignmentOption(
        string name,
        string position,
        IReadOnlyList<string> roles,
        bool isSelected,
        string role)
    {
        Name = name;
        Position = position;
        Roles = roles;
        _isSelected = isSelected;
        _role = role;
    }

    public string Name { get; }
    public string Position { get; }
    public IReadOnlyList<string> Roles { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public string Role
    {
        get => _role;
        set => SetProperty(ref _role, value);
    }
}

