using System.Collections.ObjectModel;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public sealed class TeacherProjectTopic : ViewModelBase
{
    private string _title;
    private string _description;
    private string _dueDate;
    private int _maxTeamSize;
    private bool _isOpen;

    public TeacherProjectTopic(
        string id,
        string title,
        string description,
        string className,
        string teacherName,
        int maxTeamSize,
        string dueDate)
    {
        Id = id;
        _title = title;
        _description = description;
        ClassName = className;
        TeacherName = teacherName;
        _maxTeamSize = maxTeamSize;
        _dueDate = dueDate;
        _isOpen = true;
        Teams = [];
        Teams.CollectionChanged += (_, args) =>
        {
            OnPropertyChanged(nameof(PendingTeamCount));
            OnPropertyChanged(nameof(TeamCount));
            OnPropertyChanged(nameof(HasTeams));
            OnPropertyChanged(nameof(HasNoTeams));
            if (args.NewItems is not null)
            {
                foreach (TeacherProjectTeam team in args.NewItems)
                    team.PropertyChanged += OnTeamPropertyChanged;
            }
            if (args.OldItems is not null)
            {
                foreach (TeacherProjectTeam team in args.OldItems)
                    team.PropertyChanged -= OnTeamPropertyChanged;
            }
        };
    }

    public string Id { get; }
    public string Title { get => _title; set => SetProperty(ref _title, value); }
    public string Description { get => _description; set => SetProperty(ref _description, value); }
    public string ClassName { get; }
    public string TeacherName { get; }
    public int MaxTeamSize { get => _maxTeamSize; set => SetProperty(ref _maxTeamSize, value); }
    public string DueDate { get => _dueDate; set => SetProperty(ref _dueDate, value); }
    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (SetProperty(ref _isOpen, value))
            {
                OnPropertyChanged(nameof(StatusLabel));
                OnPropertyChanged(nameof(IsClosed));
            }
        }
    }
    public bool IsClosed => !IsOpen;
    public string StatusLabel => IsOpen ? "Đang nhận nhóm" : "Đã đóng";
    public ObservableCollection<TeacherProjectTeam> Teams { get; }
    public int TeamCount => Teams.Count;
    public bool HasTeams => Teams.Count > 0;
    public bool HasNoTeams => !HasTeams;
    public int PendingTeamCount => Teams.Count(team => team.Status == TeacherProjectTeamStatus.Pending);

    private void OnTeamPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(TeacherProjectTeam.Status))
            OnPropertyChanged(nameof(PendingTeamCount));
    }
}

