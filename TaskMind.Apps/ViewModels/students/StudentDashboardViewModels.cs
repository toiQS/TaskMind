using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Data;
using System.Windows.Threading;
using Microsoft.Win32;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Students;

public sealed record StudentSectionMenuItem(string Key, string Title, string Symbol);

public sealed record StudentSectionMetric(string Title, string Value, string Caption, string Symbol);

public sealed class StudentCourseGroup(string title, IEnumerable<StudentSectionItem> courses)
{
    public string Title { get; } = title;
    public ObservableCollection<StudentSectionItem> Courses { get; } = new(
        courses.OrderBy(
            course => course.Title,
            StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("vi-VN"), ignoreCase: true)));
    public int CourseCount => Courses.Count;
    public string CourseCountLabel => $"{CourseCount} môn";
}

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

public enum StudentExamQuestionType
{
    TrueFalse,
    Essay,
    Code
}

public sealed class StudentExamQuestion(
    string prompt,
    StudentExamQuestionType type,
    IEnumerable<string>? options = null) : ViewModelBase
{
    private string _answer = string.Empty;

    public string Prompt { get; } = prompt;
    public StudentExamQuestionType Type { get; } = type;
    public ObservableCollection<string> Options { get; } = new(options ?? Array.Empty<string>());
    public string Answer
    {
        get => _answer;
        set => SetProperty(ref _answer, value);
    }
    public bool IsTrueFalse => Type == StudentExamQuestionType.TrueFalse;
    public bool IsEssay => Type == StudentExamQuestionType.Essay;
    public bool IsCode => Type == StudentExamQuestionType.Code;
}

public sealed class StudentExam(
    string title,
    string courseName,
    string dueAt,
    int durationMinutes,
    IEnumerable<StudentExamQuestion> questions)
{
    public string Title { get; } = title;
    public string CourseName { get; } = courseName;
    public string DueAt { get; } = dueAt;
    public int DurationMinutes { get; } = durationMinutes;
    public ObservableCollection<StudentExamQuestion> Questions { get; } = new(questions);
    public string Status { get; set; } = "Chưa làm";
    public string? CodeFilePath { get; set; }
}

public sealed class StudentConversationMessage(string sender, string content, DateTime time) : ViewModelBase
{
    public string Sender { get; } = sender;
    public string Content { get; } = content;
    public DateTime Time { get; } = time;
    public string TimeLabel => Time.ToString("HH:mm");
}

public sealed class StudentConversation : ViewModelBase
{
    public StudentConversation(
        string title,
        string context,
        IEnumerable<string> members,
        IEnumerable<StudentConversationMessage> messages)
    {
        Title = title;
        Context = context;
        Members = new(members);
        Messages = new(messages);
        Messages.CollectionChanged += (_, _) => OnPropertyChanged(nameof(LastMessage));
    }

    public string Title { get; }
    public string Context { get; }
    public ObservableCollection<string> Members { get; }
    public ObservableCollection<StudentConversationMessage> Messages { get; }
    public string LastMessage => Messages.Count == 0 ? "Chưa có tin nhắn" : Messages[^1].Content;
    public void AddMessage(string content) => Messages.Add(new("Bạn", content, DateTime.Now));
}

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
    bool isEligible = true) : ViewModelBase
{
    private bool _isApplied;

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

public sealed class StudentJobDetailsViewModel : ViewModelBase
{
    private readonly StudentJob _job;
    private string _statusMessage = string.Empty;

    public StudentJobDetailsViewModel(StudentJob job)
    {
        _job = job ?? throw new ArgumentNullException(nameof(job));
        ApplyCommand = new RelayCommand(_ => Apply(), _ => CanApply);
    }

    public StudentJob Job => _job;
    public bool CanApply => _job.IsEligible && !_job.IsApplied;
    public string ApplyLabel => _job.ApplyLabel;
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }
    public RelayCommand ApplyCommand { get; }

    private void Apply()
    {
        if (!CanApply)
            return;

        _job.IsApplied = true;
        StatusMessage = "Đã ghi nhận ứng tuyển trong bản xem trước.";
        OnPropertyChanged(nameof(CanApply));
        CommandManager.InvalidateRequerySuggested();
    }
}

public sealed record StudentScheduleEvent(string Title, string Detail, DateTime StartAt, DateTime EndAt, string Type);

public sealed record StudentExperience(
    string Title,
    string Organization,
    string Role,
    string Period,
    string Detail,
    bool IsEducation);

public sealed class StudentSkill : ViewModelBase
{
    public StudentSkill(string name, int level, string category, string parent = "")
    {
        Name = name;
        Level = level;
        Category = category;
        Parent = parent;
    }

    public string Name { get; }
    public int Level { get; }
    public string Category { get; }
    public string Parent { get; }
    public string LevelLabel => $"{Level}%";
}

public sealed record StudentReview(
    string PersonName,
    string Role,
    string Organization,
    string Position,
    string Comment,
    int Score);

public sealed class StudentScheduleDay(DateTime date) : ViewModelBase
{
    private bool _isToday;
    public DateTime Date { get; } = date;
    public string DayName => Date.ToString("ddd", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
    public string DayNumber => Date.ToString("dd");
    public ObservableCollection<StudentScheduleEvent> Events { get; } = [];
    public bool IsToday
    {
        get => _isToday;
        set => SetProperty(ref _isToday, value);
    }
}

public sealed record StudentProjectMember(string Name, string Role, string Initials);

public sealed class StudentProjectTask(
    string title,
    bool isCompleted,
    string assigneeName = "",
    int weight = 1) : ViewModelBase
{
    private bool _isCompleted = isCompleted;

    public string Title { get; } = title;
    public string AssigneeName { get; } = assigneeName;
    public int Weight { get; } = weight;
    public bool IsCompleted
    {
        get => _isCompleted;
        set => SetProperty(ref _isCompleted, value);
    }
}

public sealed class StudentProjectMilestone(string title, string dueAt, IEnumerable<StudentProjectTask> tasks)
    : ViewModelBase
{
    public string Title { get; } = title;
    public string DueAt { get; } = dueAt;
    public ObservableCollection<StudentProjectTask> Tasks { get; } = new(tasks);
    public int ProgressPercent
    {
        get
        {
            var totalWeight = Tasks.Sum(task => task.Weight);
            return totalWeight == 0
                ? 0
                : (int)Math.Round(
                    (double)Tasks.Where(task => task.IsCompleted).Sum(task => task.Weight) / totalWeight * 100,
                    MidpointRounding.AwayFromZero);
        }
    }
    public string ProgressLabel =>
        $"{Tasks.Count(task => task.IsCompleted)}/{Tasks.Count} yêu cầu · " +
        $"{Tasks.Where(task => task.IsCompleted).Sum(task => task.Weight)}/{Tasks.Sum(task => task.Weight)} điểm";
    public void RefreshProgress()
    {
        OnPropertyChanged(nameof(ProgressPercent));
        OnPropertyChanged(nameof(ProgressLabel));
    }
}

public sealed class StudentProject : ViewModelBase
{
    public StudentProject(
        string id,
        string title,
        string description,
        string courseName,
        string role,
        string status,
        string updatedAt,
        IEnumerable<StudentProjectMember> members,
        IEnumerable<StudentProjectMilestone> milestones)
    {
        Id = id;
        Title = title;
        Description = description;
        CourseName = courseName;
        Role = role;
        Status = status;
        UpdatedAt = updatedAt;
        Members = members.ToArray();
        Milestones = new(milestones);
        foreach (var task in Milestones.SelectMany(milestone => milestone.Tasks))
            task.PropertyChanged += OnTaskPropertyChanged;
    }

    public string Id { get; }
    public string Title { get; }
    public string Description { get; }
    public string CourseName { get; }
    public string Role { get; }
    public string Status { get; }
    public string UpdatedAt { get; private set; }
    public IReadOnlyList<StudentProjectMember> Members { get; private set; }
    public ObservableCollection<StudentProjectMilestone> Milestones { get; }
    public void UpdateMembers(IEnumerable<StudentProjectMember> members)
    {
        ArgumentNullException.ThrowIfNull(members);
        Members = members.ToArray();
        OnPropertyChanged(nameof(Members));
    }

    public void UpdateMilestones(IEnumerable<StudentProjectMilestone> milestones, string updatedAt)
    {
        ArgumentNullException.ThrowIfNull(milestones);
        foreach (var task in Milestones.SelectMany(milestone => milestone.Tasks))
            task.PropertyChanged -= OnTaskPropertyChanged;

        Milestones.Clear();
        foreach (var milestone in milestones)
        {
            Milestones.Add(milestone);
            foreach (var task in milestone.Tasks)
                task.PropertyChanged += OnTaskPropertyChanged;
        }

        UpdatedAt = updatedAt;
        OnPropertyChanged(nameof(UpdatedAt));
        OnPropertyChanged(nameof(ProgressPercent));
    }

    public int ProgressPercent
    {
        get
        {
            var tasks = Milestones.SelectMany(milestone => milestone.Tasks).ToArray();
            var totalWeight = tasks.Sum(task => task.Weight);
            return totalWeight == 0
                ? 0
                : (int)Math.Round(
                    (double)tasks.Where(task => task.IsCompleted).Sum(task => task.Weight) / totalWeight * 100,
                    MidpointRounding.AwayFromZero);
        }
    }

    private void OnTaskPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StudentProjectTask.IsCompleted))
            OnPropertyChanged(nameof(ProgressPercent));
    }
}

public sealed class StudentProjectDetailsViewModel : ViewModelBase
{
    private string _selectedTab = "Overview";

    public StudentProjectDetailsViewModel(StudentProject project)
    {
        Project = project;
        SelectTabCommand = new RelayCommand(SelectTab);
        foreach (var milestone in Project.Milestones)
        {
            foreach (var task in milestone.Tasks)
                task.PropertyChanged += (_, _) =>
                {
                    milestone.RefreshProgress();
                    OnPropertyChanged(nameof(OverallProgressPercent));
                };
        }
    }

    public StudentProject Project { get; }
    public RelayCommand SelectTabCommand { get; }
    public bool IsOverviewSelected => _selectedTab == "Overview";
    public bool IsMembersSelected => _selectedTab == "Members";
    public bool IsProgressSelected => _selectedTab == "Progress";
    public int OverallProgressPercent
    {
        get
        {
            var tasks = Project.Milestones.SelectMany(milestone => milestone.Tasks).ToArray();
            return tasks.Length == 0 ? 0 : (int)Math.Round(tasks.Count(task => task.IsCompleted) * 100d / tasks.Length);
        }
    }

    private void SelectTab(object? parameter)
    {
        if (parameter is not string tab || tab is not ("Overview" or "Members" or "Progress"))
            throw new ArgumentException("Danh mục chi tiết dự án không hợp lệ.", nameof(parameter));
        _selectedTab = tab;
        OnPropertyChanged(nameof(IsOverviewSelected));
        OnPropertyChanged(nameof(IsMembersSelected));
        OnPropertyChanged(nameof(IsProgressSelected));
    }
}

public sealed class StudentExamViewModel : ViewModelBase
{
    private string _codeFilePath;
    private string _statusMessage = string.Empty;

    public StudentExamViewModel(StudentExam exam)
    {
        Exam = exam;
        _codeFilePath = exam.CodeFilePath ?? string.Empty;
        BrowseCodeFileCommand = new RelayCommand(_ => BrowseCodeFile());
        SubmitCommand = new RelayCommand(_ => Submit());
    }

    public StudentExam Exam { get; }
    public ObservableCollection<StudentExamQuestion> Questions => Exam.Questions;
    public string CodeFilePath
    {
        get => _codeFilePath;
        set
        {
            if (SetProperty(ref _codeFilePath, value))
            {
                Exam.CodeFilePath = value;
                OnPropertyChanged(nameof(CanSubmit));
            }
        }
    }
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }
    public bool CanSubmit => Questions.All(question =>
        question.Type == StudentExamQuestionType.Code
            ? !string.IsNullOrWhiteSpace(CodeFilePath) || !string.IsNullOrWhiteSpace(question.Answer)
            : !string.IsNullOrWhiteSpace(question.Answer));
    public RelayCommand BrowseCodeFileCommand { get; }
    public RelayCommand SubmitCommand { get; }
    public event Action? Submitted;

    private void BrowseCodeFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Chọn tệp bài làm lập trình",
            Filter = "Tệp mã nguồn|*.cs;*.py;*.js;*.ts;*.java;*.cpp;*.zip|Tất cả tệp|*.*",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog() == true)
            CodeFilePath = dialog.FileName;
    }

    private void Submit()
    {
        if (!CanSubmit)
        {
            StatusMessage = "Vui lòng trả lời tất cả câu hỏi hoặc chọn tệp mã nguồn trước khi nộp.";
            return;
        }

        Exam.Status = "Đã nộp";
        Submitted?.Invoke();
    }
}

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
    private string _reviewTab = "Given";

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
        bool isExperience = false,
        bool isSkills = false,
        bool isReviews = false,
        IEnumerable<StudentCourseGroup>? courseGroups = null,
        IEnumerable<StudentConversation>? conversations = null,
        IEnumerable<StudentJob>? jobs = null,
        IEnumerable<StudentExperience>? experiences = null,
        IEnumerable<StudentSkill>? skills = null,
        IEnumerable<StudentReview>? givenReviews = null,
        IEnumerable<StudentReview>? receivedReviews = null,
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
        IsExperience = isExperience;
        IsSkills = isSkills;
        IsReviews = isReviews;
        Experiences = new ObservableCollection<StudentExperience>(experiences ?? Array.Empty<StudentExperience>());
        Skills = new ObservableCollection<StudentSkill>(skills ?? Array.Empty<StudentSkill>());
        GivenReviews = new ObservableCollection<StudentReview>(givenReviews ?? Array.Empty<StudentReview>());
        ReceivedReviews = new ObservableCollection<StudentReview>(receivedReviews ?? Array.Empty<StudentReview>());
        CourseGroups = new ObservableCollection<StudentCourseGroup>(
            courseGroups ?? Array.Empty<StudentCourseGroup>());
        _itemsView = CollectionViewSource.GetDefaultView(Items);
        _itemsView.Filter = FilterItems;
        Conversations = new ObservableCollection<StudentConversation>(
            conversations ?? Array.Empty<StudentConversation>());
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
        SelectReviewTabCommand = new RelayCommand(parameter =>
        {
            if (parameter is string tab)
            {
                _reviewTab = tab;
                OnPropertyChanged(nameof(IsGivenReviewsSelected));
                OnPropertyChanged(nameof(IsReceivedReviewsSelected));
            }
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
    public RelayCommand SelectReviewTabCommand { get; }
    public bool IsSchedule { get; }
    public bool IsConversation { get; }
    public bool IsRegistration { get; }
    public bool IsRecruitment { get; }
    public bool IsCourses { get; }
    public bool IsExperience { get; }
    public bool IsSkills { get; }
    public bool IsReviews { get; }
    public bool IsGivenReviewsSelected => _reviewTab == "Given";
    public bool IsReceivedReviewsSelected => _reviewTab == "Received";
    public ObservableCollection<StudentExperience> Experiences { get; }
    public ObservableCollection<StudentSkill> Skills { get; }
    public ObservableCollection<StudentReview> GivenReviews { get; }
    public ObservableCollection<StudentReview> ReceivedReviews { get; }
    public bool ShowGenericItems => !IsConversation && !IsSchedule && !IsRecruitment && !IsCourses &&
                                    !IsExperience && !IsSkills && !IsReviews;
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

public sealed class StudentDashboardViewModel : RoleDashboardViewModel
{
    private readonly Dictionary<string, ViewModelBase> _sectionCache = new(StringComparer.Ordinal);
    private readonly DispatcherTimer _registrationTimer;
    private StudentSectionMenuItem _selectedSection = null!;
    private ViewModelBase _currentSection = null!;

    public StudentDashboardViewModel() : base(
        "Học viên",
        "Theo dõi việc học, hoàn thành đánh giá và kết nối với cơ hội nghề nghiệp.",
        Array.Empty<string>(),
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        Sections =
        [
            new("Overview", "Tổng quan", "T"),
            new("Profile", "Thông tin cá nhân", "HS"),
            new("Experience", "Kinh nghiệm", "KN"),
            new("Skills", "Kỹ năng", "K"),
            new("Recruitment", "Tìm kiếm việc làm", "TV"),
            new("Reviews", "Đánh giá", "DG"),
            new("Conversations", "Hội thoại", "H")
        ];
        _selectedSection = Sections[0];
        _currentSection = CreateSection(_selectedSection.Key);
        _registrationTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _registrationTimer.Tick += (_, _) => RefreshRegistrationAvailability();
        _registrationTimer.Start();
    }

    public ObservableCollection<StudentSectionMenuItem> Sections { get; }

    public StudentSectionMenuItem SelectedSection
    {
        get => _selectedSection;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetProperty(ref _selectedSection, value))
                CurrentSection = CreateSection(value.Key);
        }
    }

    public ViewModelBase CurrentSection
    {
        get => _currentSection;
        private set => SetProperty(ref _currentSection, value);
    }

    private ViewModelBase CreateSection(string key)
    {
        if (_sectionCache.TryGetValue(key, out var cached))
            return cached;

        ViewModelBase section = key switch
        {
            "Overview" => new StudentSectionViewModel(
                "Tổng quan học tập",
                "Tổng hợp môn học, kết quả, lịch sắp tới và các việc cần hoàn thành.",
                [
                    new("Môn học đang theo học", "4", "Trong học kỳ hiện tại", "M"),
                    new("Bài kiểm tra", "2", "Có bài sắp đến hạn", "KT"),
                    new("Dự án đang tham gia", "2", "1 nhiệm vụ cần cập nhật", "DA"),
                    new("Điểm trung bình", "8.4", "Kết quả học kỳ", "★")
                ],
                [
                    new("Kiểm tra C# cơ bản", "Lớp Lập trình .NET", "Sắp đến hạn", "Ngày mai"),
                    new("Đăng ký học kỳ mới", "Đợt đăng ký do nhà trường thông báo", "Đang mở", "Đến 15/12"),
                    new("Dự án GreenTech", "Nhóm đã giao nhiệm vụ mới", "Cập nhật mới", "35 phút trước")
                ]),
            "Profile" => new StudentSectionViewModel(
                "Thông tin cá nhân học viên",
                "Thông tin hồ sơ học tập được nhà trường xác nhận.",
                [
                    new("Mã học viên", "HV001", "Hồ sơ đang hoạt động", "ID"),
                    new("Lớp", "CNTT-K26A", "Năm học 2026–2027", "L"),
                    new("Cố vấn học tập", "Cô Minh", "Khoa Công nghệ thông tin", "GV")
                ],
                [
                    new("Họ và tên", "Nguyễn Minh Anh", "Đã xác minh", "Cá nhân"),
                    new("Email", StudentProjectsViewModel.PreviewStudentEmail, "Đã xác minh", "Liên hệ"),
                    new("Trường", "Trường Công nghệ TaskMind", "Đang theo học", "Tổ chức"),
                    new("Ngày nhập học", "05/09/2026", "Năm học 2026–2027", "Học tập")
                ]),
            "Experience" => new StudentSectionViewModel(
                "Kinh nghiệm",
                "Ghi nhận quá trình học tập tại cơ sở đào tạo trước, sau đó sắp xếp theo từng giai đoạn làm việc tại doanh nghiệp.",
                [
                    new("Quá trình đào tạo", "1", "Từ cơ sở đào tạo", "ĐH"),
                    new("Doanh nghiệp", "2", "Các giai đoạn đã làm việc", "DN"),
                    new("Tổng thời gian", "18 tháng", "Tính theo doanh nghiệp", "TG")
                ],
                isExperience: true,
                experiences:
                [
                    new("Kỳ đào tạo đại học", "Trường Công nghệ TaskMind", "Học viên ngành Công nghệ thông tin", "2023 – 2026", "Hoàn thành chương trình; đã học C#, .NET, cơ sở dữ liệu và thiết kế phần mềm.", true),
                    new("Thực tập sinh phát triển .NET", "GreenTech", "Thực tập sinh", "01/2026 – 06/2026", "Phát triển API, xử lý dữ liệu và tham gia kiểm thử hệ thống.", false),
                    new("Lập trình viên bán thời gian", "TaskMind Studio", "Junior Developer", "07/2026 – nay", "Xây dựng giao diện WPF, tối ưu luồng ứng dụng và hỗ trợ khâu bảo trì.", false)
                ],
                dataNotice: "KINH NGHIỆM ĐÀO TẠO ĐƯỢC GHI TRƯỚC · TIẾP THEO LÀ CÁC GIAI ĐOẠN LÀM VIỆC THEO DOANH NGHIỆP"),
            "Skills" => new StudentSectionViewModel(
                "Kỹ năng",
                "Thống kê mức độ thành thạo và quan hệ logic giữa các kỹ năng cá nhân.",
                [
                    new("Tổng kỹ năng", "8", "Đã ghi nhận", "K"),
                    new("Đã chứng nhận", "5", "Kết quả bài kiểm tra", "✓"),
                    new("Cần nâng cao", "3", "Mức dưới 70%", "↑")
                ],
                isSkills: true,
                skills:
                [
                    new("C#", 85, "Lập trình"),
                    new(".NET", 78, "Lập trình", "C#"),
                    new("WPF", 72, "Giao diện", ".NET"),
                    new("SQL", 68, "Dữ liệu"),
                    new("API", 74, "Kiến trúc", ".NET"),
                    new("Thiết kế UI/UX", 76, "Thiết kế"),
                    new("Phân tích yêu cầu", 82, "Nghiệp vụ"),
                    new("Làm việc nhóm", 88, "Mềm")
                ],
                dataNotice: "BÀI KIỂM TRA ĐỘC LẬP SẼ ĐƯỢC GỬI TỚI QUẢN TRỊ HỆ THỐNG ĐỂ CHẤM TRỰC TIẾP"),
            "Conversations" => new StudentSectionViewModel(
                "Hội thoại",
                "Trao đổi với người dùng ngoài nhân sự trực thuộc doanh nghiệp và học viên trực thuộc cơ sở đào tạo.",
                [
                    new("Cuộc trò chuyện", "3", "Giảng viên, nhà trường, nhóm", "H"),
                    new("Tin chưa đọc", "2", "Cần phản hồi", "!")
                ],
                isConversation: true,
                conversations:
                [
                    new("Giảng viên lớp .NET", "Lớp Lập trình .NET · Học kỳ I",
                        ["Cô Minh · Giảng viên", "Nguyễn Minh Anh · Học viên", "Trần Quốc Bảo · Học viên"],
                        [
                            new("Cô Minh", "Tài liệu buổi học tiếp theo đã sẵn sàng.", DateTime.Today.AddHours(9)),
                            new("Bạn", "Em cảm ơn cô, em sẽ xem trước tài liệu ạ.", DateTime.Today.AddHours(9).AddMinutes(12))
                        ]),
                    new("Nhóm dự án GreenTech", "Dự án học tập · GreenTech",
                        ["Nguyễn Minh Anh · Học viên", "Phạm Quốc Bảo · Học viên", "Võ Ngọc Mai · Học viên"],
                        [
                            new("Phạm Quốc Bảo", "Bản kiểm thử đã sẵn sàng.", DateTime.Today.AddHours(10)),
                            new("Bạn", "Mình sẽ xem lại trong hôm nay.", DateTime.Today.AddHours(10).AddMinutes(15))
                        ]),
                    new("Phòng Đào tạo", "Thông báo nhà trường",
                        ["Phòng Đào tạo · Nhà trường", "Nguyễn Minh Anh · Học viên"],
                        [new("Phòng Đào tạo", "Kế hoạch học kỳ mới đã được cập nhật.", DateTime.Today.AddDays(-1).AddHours(15))])
                ]),
            "Reviews" => new StudentSectionViewModel(
                "Đánh giá",
                "Quản lý đánh giá cá nhân đã gửi cho người khác và đánh giá nhận được từ người khác.",
                [
                    new("Đã đánh giá", "3", "Người khác được bạn đánh giá", "DG"),
                    new("Nhận đánh giá", "5", "Từ đồng nghiệp và quản lý", "★"),
                    new("Điểm trung bình", "4.6", "Thang điểm 5", "TB")
                ],
                isReviews: true,
                givenReviews:
                [
                    new("Trần Quốc Bảo", "Thành viên nhóm", "GreenTech", "Junior Developer", "Chủ động hỗ trợ kỹ thuật và hoàn thành nhiệm vụ đúng hạn.", 5),
                    new("Võ Ngọc Mai", "Thành viên nhóm", "TaskMind Studio", "UI/UX Designer", "Có tư duy giao diện tốt và phối hợp rõ ràng.", 4)
                ],
                receivedReviews:
                [
                    new("Cô Minh", "Giảng viên", "Trường Công nghệ TaskMind", "Giảng viên hướng dẫn", "Bài làm có nền tảng tốt, chủ động tìm hiểu thêm.", 5),
                    new("Phạm Quốc Bảo", "Quản lý dự án", "GreenTech", "Project Lead", "Xử lý dữ liệu cẩn thận và phối hợp hiệu quả.", 5)
                ],
                dataNotice: "ĐÁNH GIÁ NGƯỜI KHÁC CẦN: TÊN · VAI TRÒ · CÔNG TY · VỊ TRÍ · LỜI ĐÁNH GIÁ · THANG ĐIỂM"),
            "Recruitment" => new StudentSectionViewModel(
                "Tra cứu tuyển dụng",
                "Cơ hội thực tập và việc làm được đăng từ quản trị doanh nghiệp.",
                [
                    new("Vị trí phù hợp", "6", "Theo kỹ năng và hồ sơ", "TD"),
                    new("Hạn nộp sắp tới", "2", "Trong 7 ngày", "!")
                ],
                jobs:
                [
                    new("Thực tập sinh .NET", "GreenTech", "Khoa Công nghệ thông tin", "Phát triển phần mềm", "Thực tập", "TP. Hồ Chí Minh",
                        "Tham gia phát triển API và các chức năng cho nền tảng quản lý năng lượng.",
                        "Đang theo học ngành CNTT; biết C# cơ bản; có thể thực tập tối thiểu 3 tháng.", "12/12/2026"),
                    new("Junior UI/UX Designer", "TaskMind Studio", "Khoa Công nghệ thông tin", "Thiết kế số", "Bán thời gian", "Từ xa",
                        "Thiết kế luồng trải nghiệm, wireframe và prototype cho sản phẩm giáo dục.",
                        "Có portfolio UI/UX; sử dụng Figma; hiểu nguyên tắc thiết kế responsive.", "18/12/2026"),
                    new("Data Analyst Intern", "Công ty Dữ liệu Việt", "Khoa Kinh tế", "Phân tích dữ liệu", "Thực tập", "TP. Hồ Chí Minh",
                        "Hỗ trợ làm sạch dữ liệu và tạo báo cáo phân tích.",
                        "Biết SQL căn bản và Excel; ưu tiên có kiến thức thống kê.", "22/12/2026"),
                    new("AI Research Trainee", "TaskMind Labs", "Khoa Công nghệ thông tin", "Trí tuệ nhân tạo", "Toàn thời gian", "Hà Nội",
                        "Hỗ trợ nghiên cứu và đánh giá mô hình học máy.",
                        "Đã học Python và xác suất thống kê; điểm trung bình từ 8.0.", "28/12/2026", isEligible: false)
                ],
                isRecruitment: true),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Danh mục học viên không được hỗ trợ.")
        };

        _sectionCache.Add(key, section);
        return section;
    }

    private StudentSectionViewModel CreateExamsSection()
    {
        var codeExam = new StudentExam(
            "Bài kiểm tra C# cơ bản",
            "Lập trình .NET · Cô Minh",
            "Ngày mai, 23:59",
            45,
            [
                new("Trong C#, kiểu int là kiểu dữ liệu giá trị.", StudentExamQuestionType.TrueFalse, ["Đúng", "Sai"]),
                new("Giải thích sự khác nhau giữa interface và abstract class.", StudentExamQuestionType.Essay),
                new("Cài đặt hàm kiểm tra chuỗi palindrome. Có thể nộp câu trả lời hoặc tải tệp mã nguồn.", StudentExamQuestionType.Code)
            ]);
        var essayExam = new StudentExam(
            "Phân tích trải nghiệm người dùng",
            "Thiết kế UI/UX · Thầy Trần Minh",
            "15/12/2026, 17:00",
            30,
            [
                new("Nêu ba nguyên tắc cần ưu tiên khi thiết kế biểu mẫu đăng ký trên thiết bị di động.", StudentExamQuestionType.Essay)
            ]);
        return new StudentSectionViewModel(
            "Kiểm tra",
            "Nhận bài kiểm tra từ giảng viên, làm bài và nộp câu trả lời hoặc tệp mã nguồn trong cửa sổ riêng.",
            [
                new("Chưa làm", "2", "Có hạn nộp trong tuần", "KT"),
                new("Đã nộp", "8", "Đang chờ hoặc đã có kết quả", "N")
            ],
            [
                new(codeExam.Title, $"{codeExam.CourseName} · Đúng/Sai, tự luận và mã nguồn · {codeExam.DurationMinutes} phút",
                    codeExam.Status, codeExam.DueAt, "Mở bài kiểm tra", true, actionParameter: codeExam),
                new(essayExam.Title, $"{essayExam.CourseName} · Tự luận · {essayExam.DurationMinutes} phút",
                    essayExam.Status, essayExam.DueAt, "Mở bài kiểm tra", true, actionParameter: essayExam)
            ],
            itemAction: item =>
            {
                if (item.ActionParameter is StudentExam exam && exam.Status != "Đã nộp" &&
                    _sectionCache.TryGetValue("Exams", out var section) &&
                    section is StudentSectionViewModel studentSection)
                    studentSection.OpenExam(exam);
            },
            dataNotice: "BÀI KIỂM TRA ĐƯỢC GIAO BỞI GIẢNG VIÊN · BÀI LÀM CHỈ ĐƯỢC GHI NHẬN TRONG BẢN XEM TRƯỚC");
    }

    private static StudentSectionViewModel CreateCoursesSection()
    {
        var groups = new[]
        {
            new StudentCourseGroup(
                "Đã học và đạt",
                [
                    new("Cơ sở lập trình", "Giảng viên: Cô Lan · 3 tín chỉ", "Đã đạt", "Điểm: 8.6/10"),
                    new("Kỹ năng làm việc nhóm", "Giảng viên: Thầy Nam · 2 tín chỉ", "Đã đạt", "Điểm: 9.0/10"),
                    new("Tin học đại cương", "Giảng viên: Cô Hoa · 3 tín chỉ", "Đã đạt", "Điểm: 7.8/10")
                ]),
            new StudentCourseGroup(
                "Đang học",
                [
                    new("Cơ sở dữ liệu", "Giảng viên: Cô Lan · 4 tín chỉ", "Đang học", "Tuần 6/12"),
                    new("Lập trình .NET", "Giảng viên: Cô Minh · 3 tín chỉ", "Đang học", "Tuần 8/12"),
                    new("Thiết kế UI/UX", "Giảng viên: Thầy Trần Minh · 3 tín chỉ", "Đang học", "Tuần 7/12"),
                    new("Toán rời rạc", "Giảng viên: Thầy Phúc · 3 tín chỉ", "Đang học", "Tuần 4/10")
                ]),
            new StudentCourseGroup(
                "Chưa học",
                [
                    new("Phát triển ứng dụng di động", "3 tín chỉ · Học kỳ II", "Chưa học", "Chưa đăng ký"),
                    new("Trí tuệ nhân tạo", "4 tín chỉ · Học kỳ II", "Chưa học", "Chưa bắt đầu"),
                    new("Đồ án chuyên ngành", "5 tín chỉ · Học kỳ II", "Chưa học", "Chưa bắt đầu")
                ]),
            new StudentCourseGroup(
                "Đã học nhưng chưa đạt",
                [
                    new("Xác suất thống kê", "Giảng viên: Thầy Hùng · 3 tín chỉ", "Đã học · chưa đạt", "Điểm: 4.5/10 · Cần học lại"),
                    new("Nhập môn kinh tế", "Giảng viên: Cô Mai · 2 tín chỉ", "Đã học · chưa đạt", "Điểm: 4.0/10 · Cần học lại")
                ])
        };
        var allCourses = groups.SelectMany(group => group.Courses).ToArray();

        return new StudentSectionViewModel(
            "Môn học",
            "Môn học được phân loại theo kết quả và tiến độ để dễ theo dõi, sắp xếp theo tên trong từng nhóm.",
            [
                new("Tổng số môn", allCourses.Length.ToString(), "Đã phân loại theo trạng thái", "M"),
                new("Đang học", groups[1].CourseCount.ToString(), "Trong học kỳ hiện tại", "ĐH"),
                new("Đã học và đạt", groups[0].CourseCount.ToString(), "Đã có kết quả đạt", "✓"),
                new("Cần học lại", groups[3].CourseCount.ToString(), "Đã học nhưng chưa đạt", "!")
            ],
            isCourses: true,
            courseGroups: groups,
            dataNotice: "DỮ LIỆU HỌC TẬP MINH HỌA · KẾT QUẢ VÀ MÔN HỌC CHƯA ĐỒNG BỘ TỪ NHÀ TRƯỜNG");
    }

    private StudentSectionViewModel CreateProjectsSection()
    {
        var projects = new[]
        {
            new StudentProject(
                "EDU-PRJ-001",
                "Ứng dụng quản lý lớp học",
                "Xây dựng nền tảng hỗ trợ giảng viên và học viên quản lý hoạt động học tập.",
                "Đồ án môn Lập trình .NET",
                "Trưởng nhóm · Lập trình giao diện",
                "Đang thực hiện",
                "Cập nhật hôm nay",
                [
                    new("Nguyễn Minh Anh", "Trưởng nhóm · Lập trình giao diện", "MA"),
                    new("Trần Quốc Bảo", "Lập trình Backend", "QB"),
                    new("Võ Ngọc Mai", "Thiết kế sản phẩm", "NM")
                ],
                [
                    new("Phân tích yêu cầu", "Hoàn thành 25/11",
                    [
                        new("Thống nhất yêu cầu nghiệp vụ", true),
                        new("Phác thảo luồng người dùng", true)
                    ]),
                    new("Phát triển tính năng", "Hạn 12/12/2026",
                    [
                        new("Xây dựng màn hình quản lý lớp", true),
                        new("Tích hợp danh sách học viên", false),
                        new("Hoàn thiện giao diện lịch học", false)
                    ]),
                    new("Báo cáo và nghiệm thu", "Hạn 18/12/2026",
                    [
                        new("Viết báo cáo đồ án", false),
                        new("Chuẩn bị thuyết trình", false)
                    ])
                ]),
            new StudentProject(
                "EDU-PRJ-002",
                "GreenTech - Giải pháp năng lượng xanh",
                "Dự án liên môn về theo dõi mức tiêu thụ năng lượng và đề xuất giải pháp tiết kiệm.",
                "Dự án liên môn · Nhà trường",
                "Thành viên · Phân tích dữ liệu",
                "Đang thực hiện",
                "Cập nhật hôm qua",
                [
                    new("Nguyễn Minh Anh", "Phân tích dữ liệu", "MA"),
                    new("Phạm Quốc Bảo", "Trưởng nhóm", "QB"),
                    new("Lê Thu Hà", "Nghiên cứu", "TH")
                ],
                [
                    new("Khảo sát dữ liệu", "Hoàn thành 28/11",
                    [
                        new("Thu thập dữ liệu sử dụng điện", true),
                        new("Tổng hợp yêu cầu đề tài", true)
                    ]),
                    new("Phân tích và đề xuất", "Hạn 15/12/2026",
                    [
                        new("Phân loại dữ liệu tiêu thụ", true),
                        new("Xây dựng đề xuất tiết kiệm", false),
                        new("Chuẩn bị báo cáo nhóm", false)
                    ])
                ])
        };
        var items = projects.Select(project => new StudentSectionItem(
            project.Title,
            $"{project.CourseName} · {project.Role}",
            project.Status,
            $"{project.ProgressPercent}% · {project.UpdatedAt}",
            "Xem chi tiết",
            true,
            actionParameter: project));
        return new StudentSectionViewModel(
            "Dự án học tập",
            "Theo dõi thông tin dự án, thành viên, các giai đoạn và nhiệm vụ được giao trong học tập ở nhà trường.",
            [
                new("Dự án đang tham gia", projects.Length.ToString(), "Môn học và dự án liên môn", "DA"),
                new("Nhiệm vụ hoàn thành", projects.SelectMany(project => project.Milestones).SelectMany(milestone => milestone.Tasks).Count(task => task.IsCompleted).ToString(), "Được cập nhật theo từng giai đoạn", "✓")
            ],
            items,
            itemAction: item =>
            {
                if (item.ActionParameter is StudentProject project &&
                    _sectionCache.TryGetValue("Projects", out var section) &&
                    section is StudentSectionViewModel studentSection)
                    studentSection.OpenProjectDetails(project);
            },
            dataNotice: "DỮ LIỆU MINH HỌA · DỰ ÁN THUỘC MÔN HỌC/HOẠT ĐỘNG NHÀ TRƯỜNG · KHÔNG CÓ MÔI TRƯỜNG DEV/TEST/PRODUCTION");
    }

    private StudentSectionViewModel CreateRegistrationSection()
    {
        var opensLater = DateTimeOffset.Now.AddDays(3);
        var items = new[]
        {
            new StudentSectionItem(
                "Phân tích dữ liệu",
                "Khoa Kinh tế · Phân tích dữ liệu · 3 tín chỉ · Cô Lan",
                "Đang mở",
                $"Nhận đăng ký đến {DateTimeOffset.Now.AddDays(7):dd/MM}",
                "Đăng ký môn",
                true,
                department: "Khoa Kinh tế",
                major: "Phân tích dữ liệu"),
            new StudentSectionItem(
                "Lập trình ứng dụng di động",
                "Khoa CNTT · Phát triển phần mềm · 3 tín chỉ · Thầy Nam",
                "Đang mở",
                $"Nhận đăng ký đến {DateTimeOffset.Now.AddDays(7):dd/MM}",
                "Đăng ký môn",
                true,
                department: "Khoa Công nghệ thông tin",
                major: "Phát triển phần mềm"),
            new StudentSectionItem(
                "Trí tuệ nhân tạo",
                "Khoa CNTT · Trí tuệ nhân tạo · 4 tín chỉ · Giảng viên sẽ được thông báo",
                $"Mở lúc {opensLater:dd/MM HH:mm}",
                "Chưa đến thời hạn",
                "Chưa mở",
                false,
                opensLater,
                department: "Khoa Công nghệ thông tin",
                major: "Trí tuệ nhân tạo")
        };
        var section = new StudentSectionViewModel(
            "Đăng ký môn học",
            "Lọc theo phòng ban, chuyên ngành hoặc tìm tên môn học. Chỉ đăng ký được trong thời gian nhà trường mở.",
            [
                new("Môn đang mở", "2", "Có thể đăng ký ngay", "ĐK"),
                new("Môn sắp mở", "1", "Tự kích hoạt đúng thời hạn", "⏱")
            ],
            items,
            isRegistration: true,
            itemAction: item =>
            {
                if (item.ActionAvailableAt is { } availableAt && DateTimeOffset.Now < availableAt)
                {
                    item.Status = $"Chỉ mở lúc {availableAt:dd/MM HH:mm}";
                    return;
                }

                if (!item.IsActionEnabled)
                    return;
                item.Status = "Đã đăng ký";
                item.ActionText = "Đã đăng ký";
                item.IsActionEnabled = false;
            },
            dataNotice: "DANH SÁCH VÀ THỜI HẠN DO NHÀ TRƯỜNG CÔNG BỐ · BẢN XEM TRƯỚC");
        return section;
    }

    private StudentSectionViewModel CreateScheduleSection()
    {
        var section = new StudentSectionViewModel(
            "Thời khóa biểu",
            "Lịch học và lịch kiểm tra theo tuần.",
            isSchedule: true);
        var today = DateTime.Today;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        section.SetWeek(monday);
        return section;
    }

    private void RefreshRegistrationAvailability()
    {
        if (!_sectionCache.TryGetValue("Registration", out var cached) ||
            cached is not StudentSectionViewModel section)
            return;

        foreach (var item in section.Items)
        {
            if (item.ActionAvailableAt is not { } availableAt || item.Status == "Đã đăng ký")
                continue;

            var isOpen = DateTimeOffset.Now >= availableAt;
            item.IsActionEnabled = isOpen;
            item.ActionText = isOpen ? "Đăng ký môn" : "Chưa mở";
            item.Status = isOpen ? "Đang mở" : $"Mở lúc {availableAt:dd/MM HH:mm}";
        }
    }
}
