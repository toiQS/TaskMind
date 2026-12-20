using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public abstract class AdminCategoryViewModel : ViewModelBase
{
    protected AdminCategoryViewModel(
        string title,
        string description,
        string recordsTitle,
        IEnumerable<DashboardMetric> metrics,
        IEnumerable<DashboardActivity> records,
        IEnumerable<DashboardShortcut> shortcuts)
    {
        Title = title;
        Description = description;
        RecordsTitle = recordsTitle;
        Metrics = new ObservableCollection<DashboardMetric>(metrics);
        Records = new ObservableCollection<DashboardActivity>(records);
        Shortcuts = new ObservableCollection<DashboardShortcut>(shortcuts);
    }

    public string Title { get; }
    public string Description { get; }
    public string RecordsTitle { get; }
    public virtual string DataNotice => "Dữ liệu chưa được tải từ API.";
    public ObservableCollection<DashboardMetric> Metrics { get; }
    public ObservableCollection<DashboardActivity> Records { get; }
    public ObservableCollection<DashboardShortcut> Shortcuts { get; }
}
