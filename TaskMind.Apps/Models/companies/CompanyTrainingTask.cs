using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Companies;

public sealed class CompanyTrainingTask : ViewModelBase
{
    private bool _isCompleted;

    public CompanyTrainingTask(string projectName, string requirement, bool isCompleted = false)
    {
        ProjectName = projectName;
        Requirement = requirement;
        _isCompleted = isCompleted;
    }

    public string ProjectName { get; }
    public string Requirement { get; }
    public bool IsCompleted
    {
        get => _isCompleted;
        set => SetProperty(ref _isCompleted, value);
    }
}
