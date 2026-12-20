using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Students;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Services;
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
    private string _dataNotice;
    private string _resumeReference = string.Empty;
    private string _coverLetter = string.Empty;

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
        _dataNotice = dataNotice;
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
            {
                SelectedConversation = conversation;
                _ = LoadMessagesAsync(conversation);
            }
        });
        ViewJobDetailsCommand = new RelayCommand(parameter =>
        {
            if (parameter is StudentJob job && Jobs.Contains(job))
                OpenJobDetails(job);
        });
        if (IsRecruitment)
            _ = LoadRecruitmentAsync();
        if (IsConversation)
            _ = LoadConversationsAsync();
    }

    public string Title { get; }
    public string Description { get; }
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }
    public string ResumeReference
    {
        get => _resumeReference;
        set => SetProperty(ref _resumeReference, value);
    }
    public string CoverLetter
    {
        get => _coverLetter;
        set => SetProperty(ref _coverLetter, value);
    }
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
        return (SelectedJobDepartment == "Tất cả phòng ban" || string.IsNullOrEmpty(job.Department) || job.Department == SelectedJobDepartment) &&
               (SelectedJobMajor == "Tất cả chuyên ngành" || string.IsNullOrEmpty(job.Major) || job.Major == SelectedJobMajor) &&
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

    private async void ApplyToSelectedJob()
    {
        if (SelectedJob is not { IsEligible: true, IsApplied: false } job)
            return;
        if (job.Id is not { } jobId)
            return;
        if (string.IsNullOrWhiteSpace(ResumeReference))
        {
            DataNotice = "API yêu cầu ResumeReference để ứng tuyển; màn hình chưa cung cấp hồ sơ ứng tuyển.";
            return;
        }

        try
        {
            var response = await ApiServices.Shared.PostAsync<JobApplicationResponse>(
                $"job-postings/{jobId:D}/applications",
                new { resumeReference = ResumeReference.Trim(), coverLetter = CoverLetter });
            if (!response.Succeeded)
            {
                DataNotice = response.Message;
                return;
            }

            job.IsApplied = true;
            DataNotice = response.Message;
            CommandManager.InvalidateRequerySuggested();
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu ứng tuyển đã hết thời gian chờ.";
        }
    }

    private async Task LoadRecruitmentAsync()
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<JobPage>("job-postings?page=1&pageSize=50");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Jobs.Clear();
            foreach (var posting in response.Data.Items)
            {
                Jobs.Add(new StudentJob(
                    posting.Title,
                    posting.CompanyName,
                    "",
                    "",
                    posting.EmploymentType,
                    posting.Location,
                    posting.Description,
                    posting.Requirements,
                    "",
                    id: posting.Id));
            }
            SelectedJob = Jobs.FirstOrDefault();
            DataNotice = "Tin tuyển dụng được tải từ API. Ngành/khoa, hạn nộp và điều kiện cá nhân không có trong DTO.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải việc làm đã hết thời gian chờ.";
        }
    }

    public sealed record JobPage(IReadOnlyList<JobResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record JobResponse(
        Guid Id, string Title, string CompanyName, string Location, string EmploymentType,
        string Status, string Position, string WorkingTime, decimal? SalaryMin, decimal? SalaryMax,
        string Benefits, string Description, string Requirements);
    public sealed record JobApplicationResponse(
        Guid Id, Guid JobId, string ApplicantName, string Status, DateTimeOffset AppliedAt);

    public void SetWeek(DateTime weekStart)
    {
        _weekStart = weekStart.Date;
        WeekLabel = $"{_weekStart:dd/MM} – {_weekStart.AddDays(6):dd/MM/yyyy}";
        ScheduleDays.Clear();
        for (var offset = 0; offset < 7; offset++)
        {
            var date = _weekStart.AddDays(offset);
            var day = new StudentScheduleDay(date) { IsToday = date == DateTime.Today };
            ScheduleDays.Add(day);
        }
        _ = LoadScheduleAsync(_weekStart, _weekStart.AddDays(6));
    }

    private async Task LoadScheduleAsync(DateTime from, DateTime to)
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<SchedulePage>(
                $"me/schedule?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            foreach (var entry in response.Data.Items)
            {
                var start = entry.StartsAt.LocalDateTime;
                var end = entry.EndsAt.LocalDateTime;
                var day = ScheduleDays.FirstOrDefault(item => item.Date == start.Date);
                day?.Events.Add(new(
                    entry.Title,
                    string.Join(" · ", new[] { entry.Location, entry.Category }.Where(value => !string.IsNullOrWhiteSpace(value))),
                    start,
                    end,
                    entry.Category));
            }
            DataNotice = "Thời khóa biểu được tải từ API.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải thời khóa biểu đã hết thời gian chờ.";
        }
    }

    public sealed record SchedulePage(
        IReadOnlyList<ScheduleEntryResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record ScheduleEntryResponse(
        Guid Id, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
        string Location, string Category, string Status);

    public async Task LoadDashboardAsync(string role)
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<DashboardResponse>(
                $"dashboards/{Uri.EscapeDataString(role)}");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Metrics.Clear();
            foreach (var metric in response.Data.Metrics)
                Metrics.Add(new(metric.Label, metric.Value, metric.Trend, ""));
            Items.Clear();
            foreach (var activity in response.Data.Activities)
            {
                Items.Add(new StudentSectionItem(
                    activity.Title,
                    activity.Description,
                    "",
                    activity.OccurredAt.ToLocalTime().ToString("g")));
            }
            DataNotice = "Tổng quan được tải từ API.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải tổng quan đã hết thời gian chờ.";
        }
    }

    public sealed record DashboardResponse(
        IReadOnlyList<DashboardMetricResponse> Metrics,
        IReadOnlyList<DashboardActivityResponse> Activities);
    public sealed record DashboardMetricResponse(string Label, string Value, string Trend);
    public sealed record DashboardActivityResponse(string Title, string Description, DateTimeOffset OccurredAt);

    public async Task LoadProfileAsync()
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<ProfileResponse>("me/profile");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Items.Clear();
            Items.Add(new StudentSectionItem(response.Data.DisplayName, "Họ và tên", "", "Hồ sơ cá nhân"));
            Items.Add(new StudentSectionItem(response.Data.Email, "Email", "", "Liên hệ"));
            DataNotice = "Tên và email được tải từ API; mã học viên, lớp, trường và ngày nhập học không có trong DTO.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải hồ sơ đã hết thời gian chờ.";
        }
    }

    public async Task LoadAssessmentResultsAsync()
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<AssessmentSubmissionPage>(
                "me/assessment-submissions?page=1&pageSize=100");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Items.Clear();
            Metrics.Clear();
            foreach (var item in response.Data.Items)
            {
                var score = item.Score.HasValue ? $"{item.Score:0.##}/10" : "Chưa có điểm";
                Items.Add(new StudentSectionItem(
                    $"Bài đánh giá {item.AssessmentId:D}",
                    $"Mã bài nộp: {item.Id:D}",
                    item.Status,
                    score));
            }
            Metrics.Add(new("Bài nộp", response.Data.TotalCount.ToString(), "Từ API bài đánh giá", "KQ"));
            Metrics.Add(new(
                "Đã chấm",
                response.Data.Items.Count(item => item.Score.HasValue).ToString(),
                "Trong trang hiện tại",
                "✓"));
            DataNotice = "Bài nộp và điểm được tải từ API; DTO không có tên khóa học/giảng viên.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải kết quả đã hết thời gian chờ.";
        }
    }

    public async Task LoadAvailableAssessmentsAsync()
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<AssessmentPage>(
                "assessments/available?page=1&pageSize=100");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Items.Clear();
            Metrics.Clear();
            foreach (var assessment in response.Data.Items)
            {
                Items.Add(new StudentSectionItem(
                    assessment.Title,
                    $"{assessment.Category} · {assessment.QuestionCount} câu · {assessment.Description}",
                    assessment.Status,
                    assessment.DueAt?.ToLocalTime().ToString("g") ?? ""));
            }
            Metrics.Add(new("Bài đánh giá khả dụng", response.Data.TotalCount.ToString(), "Từ API", "KT"));
            DataNotice = "Bài đánh giá được tải từ API. API không có endpoint lấy câu hỏi nên không thể bắt đầu/nộp bài.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải bài đánh giá đã hết thời gian chờ.";
        }
    }

    public sealed record ProfileResponse(Guid UserId, string DisplayName, string Email);
    public sealed record AssessmentSubmissionPage(
        IReadOnlyList<AssessmentSubmissionResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record AssessmentSubmissionResponse(
        Guid Id, Guid AssessmentId, string Status, decimal? Score, DateTimeOffset? SubmittedAt);
    public sealed record AssessmentPage(
        IReadOnlyList<AssessmentResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record AssessmentResponse(
        Guid Id, string Title, string Category, int QuestionCount, DateTimeOffset? DueAt,
        string Status, string Description);

    private async void SendMessage()
    {
        var message = MessageText.Trim();
        if (message.Length == 0 || SelectedConversation?.ConversationId is not { } conversationId)
        {
            if (message.Length > 0)
                DataNotice = "Không thể gửi tin nhắn vì hội thoại chưa có mã API.";
            return;
        }

        try
        {
            var response = await ApiServices.Shared.PostAsync<MessageResponse>(
                $"conversations/{conversationId:D}/messages",
                new { content = message });
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            SelectedConversation.AddMessage(response.Data.Content);
            MessageText = string.Empty;
            DataNotice = response.Message;
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu gửi tin nhắn đã hết thời gian chờ.";
        }
    }

    private async Task LoadConversationsAsync()
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<ConversationPage>("conversations?page=1&pageSize=30");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Conversations.Clear();
            foreach (var item in response.Data.Items)
            {
                Conversations.Add(new StudentConversation(
                    item.Title,
                    "Hội thoại",
                    item.Participants.Select(participant => participant.DisplayName),
                    [],
                    conversationId: item.Id));
            }
            SelectedConversation = Conversations.FirstOrDefault();
            if (SelectedConversation is not null)
                await LoadMessagesAsync(SelectedConversation);
            DataNotice = "Hội thoại được tải từ API; API trả tên tổng quát và thông tin thành viên giới hạn.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải hội thoại đã hết thời gian chờ.";
        }
    }

    private async Task LoadMessagesAsync(StudentConversation conversation)
    {
        if (conversation.ConversationId is not { } conversationId)
            return;
        try
        {
            var response = await ApiServices.Shared.GetAsync<MessagePage>(
                $"conversations/{conversationId:D}/messages?page=1&pageSize=100");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            conversation.Messages.Clear();
            foreach (var message in response.Data.Items)
            {
                conversation.Messages.Add(new StudentConversationMessage(
                    "Thành viên", message.Content, message.SentAt.LocalDateTime));
            }
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải tin nhắn đã hết thời gian chờ.";
        }
    }

    public sealed record ConversationPage(
        IReadOnlyList<ConversationResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record ConversationResponse(
        Guid Id, string Title, IReadOnlyList<ParticipantResponse> Participants, DateTimeOffset? LastMessageAt);
    public sealed record ParticipantResponse(Guid UserId, string DisplayName, string Role);
    public sealed record MessagePage(
        IReadOnlyList<MessageResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record MessageResponse(
        Guid Id, Guid ConversationId, Guid SenderId, string Content, DateTimeOffset SentAt, bool IsWithdrawn);
}

