using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Companies;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffMyTrainingViewModel : ViewModelBase
{
    public StaffMyTrainingViewModel(string staffName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(staffName);
        StaffName = staffName;
        Assignments = new ObservableCollection<CompanyTrainingProgram>(
            CompanyTrainingWorkspace.Programs.Where(program =>
                program.IsAssigned &&
                string.Equals(program.TargetNewHire, staffName, StringComparison.OrdinalIgnoreCase)));
    }

    public string StaffName { get; }
    public ObservableCollection<CompanyTrainingProgram> Assignments { get; }
    public int AssignmentCount => Assignments.Count;
}
