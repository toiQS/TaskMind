using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Students;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentSectionViewModel : ViewModelBase
{
    private const string PreviewCourseClassName = "Lập trình .NET";
    private const string PreviewStudentCode = "HV001";
    private string _messageText = string.Empty;
    private string _weekLabel = string.Empty;
    private DateTime _weekStart;
    private string _searchText = string.Empty;
    private string _selectedDepartment = "Tất cả phòng ban";
    private string _selectedMajor = "Tất cả chuyên ngành";
    private ICollectionView _itemsView = null!;
    private string _selectedConversationTab = "Details";
    private string _jobSearchText = string.Empty;
    private string _selectedJobDepartment = "Tất cả phòng ban";
    private string _selectedJobMajor = "Tất cả chuyên ngành";
    private string _selectedJobType = "Tất cả hình thức";
    private string _selectedJobLocation = "Tất cả địa điểm";
    private StudentJob? _selectedJob;
    private ICollectionView _jobsView = null!;
    private StudentConversation? _selectedConversation;
    private readonly HashSet<TeacherAssessment> _observedAssignedAssessments = [];
    private readonly HashSet<TeacherProjectTopic> _observedProjectTopics = [];

    public StudentSectionViewModel(
        string title,
        string description,
        IEnumerable<StudentSectionMetric>? metrics = null,
        IEnumerable<StudentSectionItem>? items = null,
        Action<StudentSectionItem>? itemAction = null,
        bool isSchedule = false,
        bool isConversation = false,
        bool isRegistration = false,
        bool isRecruitment = false,
        bool isCourses = false,
        IEnumerable<StudentCourseGroup>? courseGroups = null,
        IEnumerable<StudentConversation>? conversations = null,
        IEnumerable<StudentJob>? jobs = null,
        string dataNotice = "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API")
    {
        Title = title;
        Description = description;
        DataNotice = dataNotice;
        Metrics = new ObservableCollection<StudentSectionMetric>(metrics ?? Array.Empty<StudentSectionMetric>());
        Items = new ObservableCollection<StudentSectionItem>(items ?? Array.Empty<StudentSectionItem>());
        IsSchedule = isSchedule;
        IsConversation = isConversation;
        IsRegistration = isRegistration;
        IsRecruitment = isRecruitment;
        IsCourses = isCourses;
        CourseGroups = new ObservableCollection<StudentCourseGroup>(
            courseGroups ?? Array.Empty<StudentCourseGroup>());
        _itemsView = CollectionViewSource.GetDefaultView(Items);
        _itemsView.Filter = FilterItems;
        Conversations = conversations is ObservableCollection<StudentConversation> sharedConversations
            ? sharedConversations
            : new ObservableCollection<StudentConversation>(conversations ?? Array.Empty<StudentConversation>());
        Conversations.CollectionChanged += (_, _) =>
        {
            var countMetric = Metrics.FirstOrDefault(metric => metric.Title == "Cuộc trò chuyện");
            if (countMetric is null)
                return;
            var index = Metrics.IndexOf(countMetric);
            Metrics[index] = countMetric with { Value = Conversations.Count.ToString() };
        };
        SelectedConversation = Conversations.FirstOrDefault();
        Jobs = [];
        foreach (var job in jobs ?? Array.Empty<StudentJob>())
            Jobs.Add(job);
        SelectedJob = Jobs.FirstOrDefault();
        _jobsView = CollectionViewSource.GetDefaultView(Jobs);
        _jobsView.Filter = FilterJobs;
        ScheduleDays = [];
        if (IsSchedule)
        {
            TeacherAssessmentStore.AssignedAssessments.CollectionChanged += OnAssignedAssessmentsChanged;
            TeacherProjectTopicStore.Topics.CollectionChanged += OnProjectTopicsChanged;
            SyncObservedScheduleItems();
        }
        ItemActionCommand = new RelayCommand(
            parameter =>
            {
                if (parameter is StudentSectionItem item)
                {
                    if (item.IsActionEnabled)
                        itemAction?.Invoke(item);
                }
            },
            parameter => parameter is StudentSectionItem { ActionText.Length: > 0 });
        SendMessageCommand = new RelayCommand(_ => SendMessage(), _ => !string.IsNullOrWhiteSpace(MessageText));
        SelectConversationTabCommand = new RelayCommand(SelectConversationTab);
        ApplyToJobCommand = new RelayCommand(_ => ApplyToSelectedJob(),
            _ => SelectedJob is { IsEligible: true, IsApplied: false });
        PreviousWeekCommand = new RelayCommand(_ => SetWeek(_weekStart.AddDays(-7)), _ => IsSchedule);
        NextWeekCommand = new RelayCommand(_ => SetWeek(_weekStart.AddDays(7)), _ => IsSchedule);
        SelectConversationCommand = new RelayCommand(parameter =>
        {
            if (parameter is StudentConversation conversation && Conversations.Contains(conversation))
                SelectedConversation = conversation;
        });
        ViewJobDetailsCommand = new RelayCommand(parameter =>
        {
            if (parameter is StudentJob job && Jobs.Contains(job))
                OpenJobDetails(job);
        });
    }

    public string Title { get; }
    public string Description { get; }
    public string DataNotice { get; }
    public ObservableCollection<StudentSectionMetric> Metrics { get; }
    public ObservableCollection<StudentCourseGroup> CourseGroups { get; }
    public ObservableCollection<StudentSectionItem> Items { get; }
    public ObservableCollection<StudentConversation> Conversations { get; }
    public ObservableCollection<StudentJob> Jobs { get; }
    public ObservableCollection<StudentScheduleDay> ScheduleDays { get; }
    public ICollectionView JobsView => _jobsView;
    public ICollectionView ItemsView => _itemsView;
    public RelayCommand ItemActionCommand { get; }
    public RelayCommand SendMessageCommand { get; }
    public RelayCommand PreviousWeekCommand { get; }
    public RelayCommand NextWeekCommand { get; }
    public RelayCommand SelectConversationTabCommand { get; }
    public RelayCommand ApplyToJobCommand { get; }
    public RelayCommand SelectConversationCommand { get; }
    public RelayCommand ViewJobDetailsCommand { get; }
    public bool IsSchedule { get; }
    public bool IsConversation { get; }
    public bool IsRegistration { get; }
    public bool IsRecruitment { get; }
    public bool IsCourses { get; }
    public bool ShowGenericItems => !IsConversation && !IsSchedule && !IsRecruitment && !IsCourses;
    public double GenericItemsMaxHeight => IsRegistration ? 480 : double.PositiveInfinity;
    public bool HasMetrics => Metrics.Count > 0;
    public string WeekLabel
    {
        get => _weekLabel;
        private set => SetProperty(ref _weekLabel, value);
    }
    public string MessageText
    {
        get => _messageText;
        set => SetProperty(ref _messageText, value);
    }
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                _itemsView.Refresh();
        }
    }

    public string JobSearchText
    {
        get => _jobSearchText;
        set
        {
            if (SetProperty(ref _jobSearchText, value))
                _jobsView.Refresh();
        }
    }

    public string SelectedJobType
    {
        get => _selectedJobType;
        set
        {
            if (SetProperty(ref _selectedJobType, value))
                _jobsView.Refresh();
        }
    }

    public string SelectedJobDepartment
    {
        get => _selectedJobDepartment;
        set
        {
            if (SetProperty(ref _selectedJobDepartment, value))
                _jobsView.Refresh();
        }
    }

    public string SelectedJobMajor
    {
        get => _selectedJobMajor;
        set
        {
            if (SetProperty(ref _selectedJobMajor, value))
                _jobsView.Refresh();
        }
    }

    public string SelectedJobLocation
    {
        get => _selectedJobLocation;
        set
        {
            if (SetProperty(ref _selectedJobLocation, value))
                _jobsView.Refresh();
        }
    }

    public StudentJob? SelectedJob
    {
        get => _selectedJob;
        set
        {
            if (SetProperty(ref _selectedJob, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    public StudentConversation? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            if (SetProperty(ref _selectedConversation, value))
                OnPropertyChanged(nameof(HasSelectedConversation));
        }
    }

    public bool HasSelectedConversation => SelectedConversation is not null;
    public bool IsConversationDetailsSelected => _selectedConversationTab == "Details";
    public bool IsConversationMembersSelected => _selectedConversationTab == "Members";
    public IReadOnlyList<string> JobTypes { get; } =
        ["Tất cả hình thức", "Thực tập", "Toàn thời gian", "Bán thời gian"];
    public IReadOnlyList<string> JobDepartments { get; } =
        ["Tất cả phòng ban", "Khoa Công nghệ thông tin", "Khoa Kinh tế"];
    public IReadOnlyList<string> JobMajors { get; } =
        ["Tất cả chuyên ngành", "Phát triển phần mềm", "Thiết kế số", "Phân tích dữ liệu", "Trí tuệ nhân tạo"];
    public IReadOnlyList<string> JobLocations { get; } =
        ["Tất cả địa điểm", "TP. Hồ Chí Minh", "Hà Nội", "Từ xa"];
    public string SelectedDepartment
    {
        get => _selectedDepartment;
        set
        {
            if (SetProperty(ref _selectedDepartment, value))
                _itemsView.Refresh();
        }
    }
    public string SelectedMajor
    {
        get => _selectedMajor;
        set
        {
            if (SetProperty(ref _selectedMajor, value))
                _itemsView.Refresh();
        }
    }
    public IReadOnlyList<string> Departments { get; } =
        ["Tất cả phòng ban", "Khoa Công nghệ thông tin", "Khoa Kinh tế"];
    public IReadOnlyList<string> Majors { get; } =
        ["Tất cả chuyên ngành", "Phát triển phần mềm", "Thiết kế số", "Phân tích dữ liệu", "Trí tuệ nhân tạo"];
    public event Action<StudentExam>? ExamOpenRequested;
    public event Action<StudentJob>? JobDetailsRequested;
    public event Action<StudentProject>? ProjectDetailsRequested;

    public void OpenExam(StudentExam exam) => ExamOpenRequested?.Invoke(exam);

    private bool FilterItems(object item)
    {
        if (item is not StudentSectionItem entry)
            return false;

        return (SelectedDepartment == "Tất cả phòng ban" || entry.Department == SelectedDepartment) &&
               (SelectedMajor == "Tất cả chuyên ngành" || entry.Major == SelectedMajor) &&
               (string.IsNullOrWhiteSpace(SearchText) ||
                entry.Title.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                entry.Detail.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
    }

    private bool FilterJobs(object item)
    {
        if (item is not StudentJob job)
            return false;
        return (SelectedJobDepartment == "Tất cả phòng ban" || job.Department == SelectedJobDepartment) &&
               (SelectedJobMajor == "Tất cả chuyên ngành" || job.Major == SelectedJobMajor) &&
               (SelectedJobType == "Tất cả hình thức" || job.JobType == SelectedJobType) &&
               (SelectedJobLocation == "Tất cả địa điểm" || job.Location == SelectedJobLocation) &&
               (string.IsNullOrWhiteSpace(JobSearchText) ||
                job.Title.Contains(JobSearchText, StringComparison.OrdinalIgnoreCase) ||
                job.Company.Contains(JobSearchText, StringComparison.OrdinalIgnoreCase) ||
                job.Major.Contains(JobSearchText, StringComparison.OrdinalIgnoreCase));
    }

    private void SelectConversationTab(object? parameter)
    {
        if (parameter is not string tab || tab is not ("Details" or "Members"))
            throw new ArgumentException("Thẻ hội thoại không hợp lệ.", nameof(parameter));
        _selectedConversationTab = tab;
        OnPropertyChanged(nameof(IsConversationDetailsSelected));
        OnPropertyChanged(nameof(IsConversationMembersSelected));
    }

    public void OpenJobDetails(StudentJob job)
    {
        SelectedJob = job;
        JobDetailsRequested?.Invoke(job);
    }

    public void OpenProjectDetails(StudentProject project) => ProjectDetailsRequested?.Invoke(project);

    private void ApplyToSelectedJob()
    {
        if (SelectedJob is not { IsEligible: true, IsApplied: false } job)
            return;
        job.IsApplied = true;
        CommandManager.InvalidateRequerySuggested();
    }

    public void SetWeek(DateTime weekStart)
    {
        _weekStart = weekStart.Date;
        WeekLabel = $"{_weekStart:dd/MM} – {_weekStart.AddDays(6):dd/MM/yyyy}";
        ScheduleDays.Clear();
        for (var offset = 0; offset < 7; offset++)
        {
            var date = _weekStart.AddDays(offset);
            var day = new StudentScheduleDay(date) { IsToday = date == DateTime.Today };
            if (offset is 0 or 2 or 4)
                day.Events.Add(new("Lập trình .NET", "Phòng A203 · Cô Minh", date.AddHours(8), date.AddHours(10), "Học"));
            if (offset is 1 or 3)
                day.Events.Add(new("Thiết kế UI/UX", "Phòng B105 · Thầy Trần Minh", date.AddHours(13).AddMinutes(30), date.AddHours(15).AddMinutes(30), "Học"));
            AddAssignedAssessmentDeadlines(day);
            AddProjectDeadlines(day);
            ScheduleDays.Add(day);
        }
    }

    private void AddAssignedAssessmentDeadlines(StudentScheduleDay day)
    {
        foreach (var assessment in TeacherAssessmentStore.AssignedAssessments.Where(assessment =>
                     assessment.IsAssigned &&
                     assessment.ClassName.Equals(PreviewCourseClassName, StringComparison.OrdinalIgnoreCase) &&
                     assessment.Submissions.Any(submission =>
                         submission.StudentCode.Equals(PreviewStudentCode, StringComparison.OrdinalIgnoreCase))))
        {
            if (!TryParseScheduleDate(assessment.DueDate, out var dueDate) || dueDate != day.Date)
                continue;

            var deadline = dueDate.AddHours(23).AddMinutes(59);
            day.Events.Add(new(
                assessment.Title,
                $"{assessment.ClassName} · Hạn nộp bài kiểm tra",
                deadline,
                deadline,
                "Hạn nộp"));
        }
    }

    private void AddProjectDeadlines(StudentScheduleDay day)
    {
        foreach (var topic in TeacherProjectTopicStore.Topics.Where(topic =>
                     topic.ClassName.Equals(PreviewCourseClassName, StringComparison.OrdinalIgnoreCase)))
        {
            if (!TryParseScheduleDate(topic.DueDate, out var dueDate) || dueDate != day.Date)
                continue;

            var deadline = dueDate.AddHours(23).AddMinutes(59);
            day.Events.Add(new(
                topic.Title,
                $"{topic.ClassName} · Hạn hoàn thành dự án",
                deadline,
                deadline,
                "Hạn dự án"));
        }
    }

    private void OnAssignedAssessmentsChanged(
        object? sender,
        System.Collections.Specialized.NotifyCollectionChangedEventArgs args) =>
        SyncObservedScheduleItems();

    private void OnProjectTopicsChanged(
        object? sender,
        System.Collections.Specialized.NotifyCollectionChangedEventArgs args) =>
        SyncObservedScheduleItems();

    private void SyncObservedScheduleItems()
    {
        SyncObservedItems(
            TeacherAssessmentStore.AssignedAssessments,
            _observedAssignedAssessments,
            OnScheduleAssessmentChanged);
        SyncObservedItems(
            TeacherProjectTopicStore.Topics,
            _observedProjectTopics,
            OnScheduleProjectChanged);
        RefreshCurrentScheduleWeek();
    }

    private static void SyncObservedItems<T>(
        IEnumerable<T> items,
        HashSet<T> observed,
        PropertyChangedEventHandler handler) where T : ViewModelBase
    {
        var current = items.ToHashSet();
        foreach (var item in current)
        {
            if (observed.Add(item))
                item.PropertyChanged += handler;
        }
        foreach (var item in observed.Except(current).ToArray())
        {
            observed.Remove(item);
            item.PropertyChanged -= handler;
        }
    }

    private void OnScheduleAssessmentChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(TeacherAssessment.Title) or
            nameof(TeacherAssessment.ClassName) or
            nameof(TeacherAssessment.DueDate) or
            nameof(TeacherAssessment.IsAssigned))
            RefreshCurrentScheduleWeek();
    }

    private void OnScheduleProjectChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(TeacherProjectTopic.Title) or
            nameof(TeacherProjectTopic.DueDate))
            RefreshCurrentScheduleWeek();
    }

    private void RefreshCurrentScheduleWeek()
    {
        if (IsSchedule && _weekStart != default)
            SetWeek(_weekStart);
    }

    private static bool TryParseScheduleDate(string value, out DateTime date) =>
        DateTime.TryParseExact(
            value,
            "dd/MM/yyyy",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out date);

    private void SendMessage()
    {
        var message = MessageText.Trim();
        if (message.Length == 0)
            return;

        SelectedConversation?.AddMessage(message);
        MessageText = string.Empty;
    }
}

