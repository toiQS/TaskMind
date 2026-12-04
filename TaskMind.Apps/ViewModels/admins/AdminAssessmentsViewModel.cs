using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed record AdminAssessmentQuestion(
    string Type,
    string Prompt,
    string Options,
    decimal Points,
    string CorrectAnswer = "")
{
    public string CorrectAnswerLabel => string.IsNullOrWhiteSpace(CorrectAnswer)
        ? "Chấm thủ công"
        : $"Đáp án: {CorrectAnswer}";
}

public sealed record AdminAssessmentPaper(
    string Id,
    string Title,
    string Skill,
    string SkillLevel,
    int DurationMinutes,
    IReadOnlyList<AdminAssessmentQuestion> Questions,
    bool IsActive)
{
    public string QuestionTypeSummary => string.Join(" · ",
        Questions.Select(question => question.Type).Distinct(StringComparer.Ordinal));
    public string QuestionCountLabel => $"{Questions.Count} câu";
    public string AssignmentLabel => IsActive
        ? $"Tự động giao ngẫu nhiên · {SkillLevel}"
        : "Đang tạm đóng";
}

public sealed record AdminAssessmentFile(string FileName, string? Content)
{
    public bool IsReadable => Content is not null;
}

public sealed record AdminAssessmentSubmission(
    string Id,
    string UserName,
    string AssessmentTitle,
    string Skill,
    string SkillLevel,
    string SubmittedAt,
    string AnswerSummary,
    decimal? Score = null,
    string? Feedback = null,
    IReadOnlyList<AdminAssessmentFile>? AttachedFiles = null,
    bool RequiresFileReview = false)
{
    public IReadOnlyList<AdminAssessmentFile> Files =>
        AttachedFiles ?? Array.Empty<AdminAssessmentFile>();
    public bool CanGrade => !RequiresFileReview ||
                            (Files.Count > 0 && Files.All(file => file.IsReadable));
    public bool IsGraded => Score.HasValue;
    public string Status => IsGraded ? $"Đã chấm · {Score:0.##}/10" : "Chờ Admin chấm";
    public string FeedbackLabel => Feedback ?? string.Empty;
}

public sealed class AdminAssessmentsViewModel : ViewModelBase
{
    private bool _isCreateDialogOpen;
    private bool _isGradeDialogOpen;
    private string _newAssessmentTitle = string.Empty;
    private string _newAssessmentDuration = "45";
    private string _selectedSkill = string.Empty;
    private string _selectedSkillLevel = string.Empty;
    private string _newQuestionPrompt = string.Empty;
    private string _selectedQuestionType = string.Empty;
    private string _newQuestionOptions = string.Empty;
    private string _newQuestionCorrectAnswer = string.Empty;
    private string _newQuestionPoints = "10";
    private string _gradeScore = string.Empty;
    private string _gradeFeedback = string.Empty;
    private string _statusMessage = string.Empty;
    private string _randomAssignmentStatus = string.Empty;
    private AdminAssessmentSubmission? _selectedSubmission;
    private UserSkillAssessmentSubmission? _selectedSkillSubmission;
    private AdminAssessmentFile? _selectedSubmissionFile;
    private int _nextPaperNumber = 107;

    public AdminAssessmentsViewModel()
    {
        Skills = ["C#", ".NET", "SQL", "Python", "Giao tiếp"];
        SkillLevels = ["Mới bắt đầu", "Cơ bản", "Trung cấp", "Nâng cao", "Chuyên gia"];
        QuestionTypes = ["Đúng / Sai", "Tự luận", "Tệp mã nguồn", "Trắc nghiệm"];
        _selectedSkill = Skills[0];
        _selectedSkillLevel = SkillLevels[1];
        _selectedQuestionType = QuestionTypes[0];
        Papers =
        [
            new("EXAM-101", "C# căn bản", "C#", "Cơ bản", 45,
                [
                    new("Đúng / Sai", "C# là ngôn ngữ có kiểu dữ liệu tĩnh.", "Đúng; Sai", 2, "Đúng"),
                    new("Tự luận", "Giải thích sự khác nhau giữa interface và abstract class.", "", 3),
                    new("Tệp mã nguồn", "Viết hàm kiểm tra chuỗi đối xứng.", "Tệp .cs, .py, .js, .ts, .java, .cpp hoặc .zip", 5)
                ], true),
            new("EXAM-102", "Truy vấn SQL", "SQL", "Trung cấp", 30,
                [
                    new("Đúng / Sai", "WHERE lọc dòng trước khi GROUP BY.", "Đúng; Sai", 3),
                    new("Tự luận", "Nêu cách xử lý bản ghi trùng trong kết quả truy vấn.", "", 7)
                ], true),
            new("EXAM-103", "Lập trình .NET", ".NET", "Nâng cao", 60,
                [
                    new("Tệp mã nguồn", "Cài đặt API truy vấn danh sách theo từ khóa.", "Tệp mã nguồn; chấm thủ công", 10)
                ], true),
            new("EXAM-104", "C# chuyên gia", "C#", "Chuyên gia", 60,
                [
                    new("Trắc nghiệm", "Vì sao nên dùng CancellationToken trong thao tác async có thể hủy?",
                        "Truyền tín hiệu hủy qua các lớp; Tự động tạo transaction; Thay thế exception", 5,
                        "Truyền tín hiệu hủy qua các lớp"),
                    new("Tự luận", "Giải thích lợi ích của immutable data trong thiết kế ứng dụng.", "", 5)
                ], true),
            new("EXAM-105", ".NET chuyên gia", ".NET", "Chuyên gia", 60,
                [
                    new("Trắc nghiệm", "DI lifetime Scoped thường phù hợp với phạm vi nào?",
                        "Một request/đơn vị công việc; Toàn thời gian chạy; Mỗi lần gọi property", 5,
                        "Một request/đơn vị công việc"),
                    new("Tự luận", "Trình bày cách xử lý exception ở ranh giới phù hợp.", "", 5)
                ], true),
            new("EXAM-106", "SQL nâng cao", "SQL", "Nâng cao", 45,
                [
                    new("Trắc nghiệm", "Index có thể gây đánh đổi nào?",
                        "Tăng chi phí ghi và dung lượng; Luôn tăng tốc mọi truy vấn; Loại bỏ khóa ngoại", 5,
                        "Tăng chi phí ghi và dung lượng"),
                    new("Tự luận", "Nêu cách dùng transaction để đảm bảo tính nhất quán dữ liệu.", "", 5)
                ], true)
        ];
        Submissions =
        [
            new("SUB-201", "Nguyễn Minh Anh", "C# căn bản", "C#", "Cơ bản", "04/12/2026 · 09:15",
                "Đã trả lời câu đúng/sai và tự luận. Tệp đính kèm: palindrome.cs",
                AttachedFiles:
                [
                    new("palindrome.cs", """
                        public static bool IsPalindrome(string value)
                        {
                            if (value is null)
                                return false;

                            var normalized = value
                                .Where(char.IsLetterOrDigit)
                                .Select(char.ToLowerInvariant)
                                .ToArray();

                            return normalized.SequenceEqual(normalized.Reverse());
                        }
                        """)
                ],
                RequiresFileReview: true),
            new("SUB-202", "Trần Quốc Bảo", "Lập trình .NET", ".NET", "Nâng cao", "04/12/2026 · 10:02",
                "Tệp mã nguồn đã nộp: search-api.zip · 4 tệp",
                AttachedFiles:
                [
                    new("src/SearchApi/Program.cs", """
                        var builder = WebApplication.CreateBuilder(args);
                        builder.Services.AddScoped<ISearchService, SearchService>();

                        var app = builder.Build();
                        app.MapGet("/search", async (
                            string query,
                            ISearchService search,
                            CancellationToken cancellationToken) =>
                            Results.Ok(await search.FindAsync(query, cancellationToken)));
                        app.Run();
                        """),
                    new("src/SearchApi/Services/SearchService.cs", """
                        public sealed class SearchService(ISearchRepository repository)
                            : ISearchService
                        {
                            public Task<IReadOnlyList<SearchResult>> FindAsync(
                                string query,
                                CancellationToken cancellationToken)
                            {
                                if (string.IsNullOrWhiteSpace(query))
                                    return Task.FromResult<IReadOnlyList<SearchResult>>([]);

                                return repository.FindAsync(query.Trim(), cancellationToken);
                            }
                        }
                        """),
                    new("src/SearchApi/Models/SearchResult.cs", """
                        public sealed record SearchResult(
                            int Id,
                            string Title,
                            string Url);
                        """),
                    new("README.md", """
                        # Search API

                        Endpoint: GET /search?query={text}
                        Empty queries return an empty result set.
                        """)
                ],
                RequiresFileReview: true),
            new("SUB-203", "Lê Thu Hà", "Truy vấn SQL", "SQL", "Trung cấp", "03/12/2026 · 16:40",
                "Đã trả lời các câu hỏi.", 8.5m, "Phân tích rõ ràng, truy vấn đúng.")
        ];
        UserSkillAssessmentStore.Submissions.CollectionChanged += OnUserSkillSubmissionsChanged;
        foreach (var submission in UserSkillAssessmentStore.Submissions)
            submission.PropertyChanged += OnUserSkillSubmissionChanged;

        OpenCreateDialogCommand = new RelayCommand(_ => OpenCreateDialog());
        CloseCreateDialogCommand = new RelayCommand(_ => IsCreateDialogOpen = false);
        AddQuestionCommand = new RelayCommand(_ => AddQuestion());
        RemoveQuestionCommand = new RelayCommand(RemoveQuestion);
        SaveAssessmentCommand = new RelayCommand(_ => SaveAssessment());
        PreviewRandomAssignmentCommand = new RelayCommand(_ => PreviewRandomAssignment());
        TogglePaperStatusCommand = new RelayCommand(TogglePaperStatus);
        OpenGradeDialogCommand = new RelayCommand(OpenGradeDialog,
            parameter => parameter is AdminAssessmentSubmission { IsGraded: false });
        CloseGradeDialogCommand = new RelayCommand(_ => IsGradeDialogOpen = false);
        GradeSubmissionCommand = new RelayCommand(_ => GradeSubmission());
        SelectSubmissionFileCommand = new RelayCommand(SelectSubmissionFile);
        OpenSkillGradeDialogCommand = new RelayCommand(OpenSkillGradeDialog,
            parameter => parameter is UserSkillAssessmentSubmission { IsGraded: false });
        GradeSkillSubmissionCommand = new RelayCommand(_ => GradeSkillSubmission());
    }

    public ObservableCollection<string> Skills { get; }
    public ObservableCollection<string> SkillLevels { get; }
    public ObservableCollection<string> QuestionTypes { get; }
    public ObservableCollection<AdminAssessmentPaper> Papers { get; }
    public ObservableCollection<AdminAssessmentSubmission> Submissions { get; }
    public ObservableCollection<AdminAssessmentQuestion> NewQuestions { get; } = [];

    public IEnumerable<AdminAssessmentSubmission> SubmittedWork =>
        Submissions.OrderBy(item => item.IsGraded)
            .ThenByDescending(item => item.SubmittedAt, StringComparer.Ordinal).ToArray();
    public ObservableCollection<UserSkillAssessmentSubmission> UserSkillSubmissions =>
        UserSkillAssessmentStore.Submissions;
    public int PendingCount => Submissions.Count(item => !item.IsGraded) +
                               UserSkillSubmissions.Count(item => !item.IsGraded);
    public int PaperCount => Papers.Count;
    public bool HasNoQuestions => NewQuestions.Count == 0;
    public bool HasNoSubmissions => Submissions.Count == 0 && UserSkillSubmissions.Count == 0;
    public bool IsAnyDialogOpen => IsCreateDialogOpen || IsGradeDialogOpen;
    public string DataNotice =>
        "DỮ LIỆU XEM TRƯỚC · Chưa kết nối API/database. Chỉ Admin hệ thống quản lý ngân hàng và chấm bài.";
    public string AssignmentNotice =>
        "Chọn kỹ năng và cấp độ để xem trước một bài đang mở phù hợp. Đây chỉ là mô phỏng, chưa giao bài thật cho người dùng.";
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }
    public string RandomAssignmentStatus
    {
        get => _randomAssignmentStatus;
        private set => SetProperty(ref _randomAssignmentStatus, value);
    }
    public string NewAssessmentTitle
    {
        get => _newAssessmentTitle;
        set => SetProperty(ref _newAssessmentTitle, value);
    }
    public string NewAssessmentDuration
    {
        get => _newAssessmentDuration;
        set => SetProperty(ref _newAssessmentDuration, value);
    }
    public string SelectedSkill
    {
        get => _selectedSkill;
        set => SetProperty(ref _selectedSkill, value);
    }
    public string SelectedSkillLevel
    {
        get => _selectedSkillLevel;
        set => SetProperty(ref _selectedSkillLevel, value);
    }
    public string NewQuestionPrompt
    {
        get => _newQuestionPrompt;
        set => SetProperty(ref _newQuestionPrompt, value);
    }
    public string SelectedQuestionType
    {
        get => _selectedQuestionType;
        set
        {
            if (SetProperty(ref _selectedQuestionType, value))
            {
                OnPropertyChanged(nameof(QuestionAnswerOptions));
                OnPropertyChanged(nameof(IsObjectiveQuestion));
            }
        }
    }
    public string NewQuestionOptions
    {
        get => _newQuestionOptions;
        set
        {
            if (SetProperty(ref _newQuestionOptions, value))
                OnPropertyChanged(nameof(QuestionAnswerOptions));
        }
    }
    public string NewQuestionCorrectAnswer
    {
        get => _newQuestionCorrectAnswer;
        set => SetProperty(ref _newQuestionCorrectAnswer, value);
    }
    public IReadOnlyList<string> QuestionAnswerOptions => SelectedQuestionType switch
    {
        "Đúng / Sai" => ["Đúng", "Sai"],
        "Trắc nghiệm" => NewQuestionOptions
            .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray(),
        _ => Array.Empty<string>()
    };
    public bool IsObjectiveQuestion =>
        SelectedQuestionType is "Đúng / Sai" or "Trắc nghiệm";
    public string NewQuestionPoints
    {
        get => _newQuestionPoints;
        set => SetProperty(ref _newQuestionPoints, value);
    }
    public string GradeScore
    {
        get => _gradeScore;
        set => SetProperty(ref _gradeScore, value);
    }
    public string GradeFeedback
    {
        get => _gradeFeedback;
        set => SetProperty(ref _gradeFeedback, value);
    }
    public AdminAssessmentSubmission? SelectedSubmission
    {
        get => _selectedSubmission;
        private set
        {
            if (SetProperty(ref _selectedSubmission, value))
            {
                OnPropertyChanged(nameof(HasSelectedSubmission));
                OnPropertyChanged(nameof(HasSelectedAdminSubmission));
            }
        }
    }
    public bool HasSelectedAdminSubmission => SelectedSubmission is not null;
    public bool HasSelectedSubmissionFiles => SelectedSubmission is { Files.Count: > 0 };
    public bool RequiresSubmissionFileReview => SelectedSubmission?.RequiresFileReview == true;
    public bool CanGradeSelectedSubmission => SelectedSubmission?.CanGrade == true;
    public string SubmissionFileReviewStatus => SelectedSubmission switch
    {
        { RequiresFileReview: false } => string.Empty,
        { Files.Count: 0 } => "Không thể chấm: bài yêu cầu mã nguồn nhưng không có tệp đính kèm.",
        { CanGrade: false } => "Không thể chấm: có tệp đính kèm không đọc được.",
        { Files.Count: > 0 } => $"Đã đọc được {SelectedSubmission.Files.Count} tệp. Xem nội dung từng tệp trước khi chấm.",
        _ => string.Empty
    };
    public AdminAssessmentFile? SelectedSubmissionFile
    {
        get => _selectedSubmissionFile;
        private set
        {
            if (SetProperty(ref _selectedSubmissionFile, value))
                OnPropertyChanged(nameof(SelectedSubmissionFileContent));
        }
    }
    public string SelectedSubmissionFileContent =>
        SelectedSubmissionFile?.Content ?? "Không thể đọc nội dung tệp này.";
    public UserSkillAssessmentSubmission? SelectedSkillSubmission
    {
        get => _selectedSkillSubmission;
        private set
        {
            if (SetProperty(ref _selectedSkillSubmission, value))
            {
                OnPropertyChanged(nameof(HasSelectedSkillSubmission));
                OnPropertyChanged(nameof(HasSelectedSubmission));
            }
        }
    }
    public bool HasSelectedSkillSubmission => SelectedSkillSubmission is not null;
    public bool HasSelectedSubmission => SelectedSubmission is not null;
    public bool IsCreateDialogOpen
    {
        get => _isCreateDialogOpen;
        private set
        {
            if (SetProperty(ref _isCreateDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }
    public bool IsGradeDialogOpen
    {
        get => _isGradeDialogOpen;
        private set
        {
            if (SetProperty(ref _isGradeDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public RelayCommand OpenCreateDialogCommand { get; }
    public RelayCommand CloseCreateDialogCommand { get; }
    public RelayCommand AddQuestionCommand { get; }
    public RelayCommand RemoveQuestionCommand { get; }
    public RelayCommand SaveAssessmentCommand { get; }
    public RelayCommand PreviewRandomAssignmentCommand { get; }
    public RelayCommand TogglePaperStatusCommand { get; }
    public RelayCommand OpenGradeDialogCommand { get; }
    public RelayCommand CloseGradeDialogCommand { get; }
    public RelayCommand GradeSubmissionCommand { get; }
    public RelayCommand SelectSubmissionFileCommand { get; }
    public RelayCommand OpenSkillGradeDialogCommand { get; }
    public RelayCommand GradeSkillSubmissionCommand { get; }

    private void OpenCreateDialog()
    {
        NewAssessmentTitle = string.Empty;
        NewAssessmentDuration = "45";
        SelectedSkill = Skills[0];
        SelectedSkillLevel = SkillLevels[1];
        NewQuestions.Clear();
        NewQuestionPrompt = string.Empty;
        NewQuestionOptions = string.Empty;
        NewQuestionCorrectAnswer = string.Empty;
        NewQuestionPoints = "10";
        SelectedQuestionType = QuestionTypes[0];
        StatusMessage = string.Empty;
        IsCreateDialogOpen = true;
        OnPropertyChanged(nameof(HasNoQuestions));
    }

    private void AddQuestion()
    {
        var prompt = NewQuestionPrompt.Trim();
        if (prompt.Length == 0)
        {
            StatusMessage = "Nhập nội dung câu hỏi hoặc yêu cầu nộp mã nguồn.";
            return;
        }
        if (!decimal.TryParse(NewQuestionPoints, NumberStyles.Number, CultureInfo.InvariantCulture,
                out var points) || points <= 0 || points > 10)
        {
            StatusMessage = "Điểm câu hỏi phải lớn hơn 0 và không vượt quá 10.";
            return;
        }

        var options = SelectedQuestionType switch
        {
            "Đúng / Sai" => "Đúng; Sai",
            "Trắc nghiệm" => string.Join("; ", NewQuestionOptions
                .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)),
            "Tệp mã nguồn" => "Tệp mã nguồn · Admin chấm thủ công",
            "Tự luận" => string.Empty,
            _ => null
        };
        if (options is null)
        {
            StatusMessage = "Chọn loại câu hỏi hợp lệ.";
            return;
        }
        if (SelectedQuestionType == "Trắc nghiệm" &&
            options.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Length < 2)
        {
            StatusMessage = "Câu trắc nghiệm cần ít nhất hai phương án, phân cách bằng dấu chấm phẩy.";
            return;
        }

        var correctAnswer = NewQuestionCorrectAnswer.Trim();
        if (IsObjectiveQuestion && !QuestionAnswerOptions.Contains(
                correctAnswer, StringComparer.OrdinalIgnoreCase))
        {
            StatusMessage = "Chọn một đáp án đúng có trong các lựa chọn.";
            return;
        }

        NewQuestions.Add(new(SelectedQuestionType, prompt, options, points, correctAnswer));
        NewQuestionPrompt = string.Empty;
        NewQuestionOptions = string.Empty;
        NewQuestionCorrectAnswer = string.Empty;
        NewQuestionPoints = "10";
        StatusMessage = $"Đã thêm câu hỏi dạng {SelectedQuestionType}.";
        OnPropertyChanged(nameof(HasNoQuestions));
    }

    private void RemoveQuestion(object? parameter)
    {
        if (parameter is not AdminAssessmentQuestion question || !NewQuestions.Remove(question))
            throw new ArgumentException("Câu hỏi cần xóa không hợp lệ.", nameof(parameter));
        OnPropertyChanged(nameof(HasNoQuestions));
    }

    private void SaveAssessment()
    {
        var title = NewAssessmentTitle.Trim();
        if (title.Length == 0)
        {
            StatusMessage = "Nhập tên bài kiểm tra.";
            return;
        }
        if (!Skills.Contains(SelectedSkill, StringComparer.Ordinal) ||
            !SkillLevels.Contains(SelectedSkillLevel, StringComparer.Ordinal) ||
            !int.TryParse(NewAssessmentDuration, out var duration) || duration is < 1 or > 240)
        {
            StatusMessage = "Chọn kỹ năng, cấp độ hợp lệ và thời lượng từ 1 đến 240 phút.";
            return;
        }
        if (NewQuestions.Count == 0)
        {
            StatusMessage = "Thêm tối thiểu một câu hỏi trước khi lưu vào ngân hàng.";
            return;
        }

        var paper = new AdminAssessmentPaper(
            $"EXAM-{_nextPaperNumber++}",
            title,
            SelectedSkill,
            SelectedSkillLevel,
            duration,
            NewQuestions.ToArray(),
            true);
        Papers.Insert(0, paper);
        IsCreateDialogOpen = false;
        StatusMessage = $"Đã lưu “{title}” vào ngân hàng xem trước; bài được bật giao ngẫu nhiên cho {SelectedSkill} · {SelectedSkillLevel}.";
        OnPropertyChanged(nameof(PaperCount));
    }

    private void PreviewRandomAssignment()
    {
        var activePapers = Papers.Where(paper =>
            paper.IsActive &&
            string.Equals(paper.Skill, SelectedSkill, StringComparison.Ordinal) &&
            string.Equals(paper.SkillLevel, SelectedSkillLevel, StringComparison.Ordinal)).ToArray();
        if (activePapers.Length == 0)
        {
            RandomAssignmentStatus =
                $"Không tìm thấy bài đang mở cho {SelectedSkill} · {SelectedSkillLevel}. Hãy tạo hoặc mở bài đúng tiêu chí.";
            return;
        }

        var selected = activePapers[Random.Shared.Next(activePapers.Length)];
        RandomAssignmentStatus =
            $"Xem trước kết quả: “{selected.Title}” phù hợp với {SelectedSkill} · {SelectedSkillLevel}. Chưa giao bài cho người dùng.";
    }

    private void TogglePaperStatus(object? parameter)
    {
        if (parameter is not AdminAssessmentPaper paper)
            throw new ArgumentException("Bài kiểm tra cần cập nhật không hợp lệ.", nameof(parameter));

        var index = Papers.IndexOf(paper);
        if (index < 0)
            throw new InvalidOperationException("Không tìm thấy bài kiểm tra trong ngân hàng.");

        Papers[index] = paper with { IsActive = !paper.IsActive };
        StatusMessage = Papers[index].IsActive
            ? $"Đã mở lại bài “{paper.Title}” cho giao bài tự động."
            : $"Đã tạm đóng bài “{paper.Title}”; bài sẽ không được chọn khi giao ngẫu nhiên.";
    }

    private void OpenGradeDialog(object? parameter)
    {
        if (parameter is not AdminAssessmentSubmission { IsGraded: false } submission)
            throw new ArgumentException("Chỉ bài đã nộp và chưa chấm mới được mở chấm điểm.", nameof(parameter));

        SelectedSubmission = submission;
        SelectedSkillSubmission = null;
        SelectedSubmissionFile = submission.Files.FirstOrDefault();
        GradeScore = string.Empty;
        GradeFeedback = string.Empty;
        StatusMessage = string.Empty;
        OnPropertyChanged(nameof(HasSelectedSubmissionFiles));
        OnPropertyChanged(nameof(RequiresSubmissionFileReview));
        OnPropertyChanged(nameof(CanGradeSelectedSubmission));
        OnPropertyChanged(nameof(SubmissionFileReviewStatus));
        IsGradeDialogOpen = true;
    }

    private void SelectSubmissionFile(object? parameter)
    {
        if (parameter is not AdminAssessmentFile file ||
            SelectedSubmission is null ||
            !SelectedSubmission.Files.Contains(file))
            throw new ArgumentException("Tệp cần xem không thuộc bài nộp đang mở.", nameof(parameter));

        SelectedSubmissionFile = file;
    }

    private void OpenSkillGradeDialog(object? parameter)
    {
        if (parameter is not UserSkillAssessmentSubmission { IsGraded: false } submission)
            throw new ArgumentException("Chỉ bài kiểm tra kỹ năng chưa chấm mới được mở.", nameof(parameter));

        SelectedSubmission = null;
        SelectedSkillSubmission = submission;
        GradeScore = string.Empty;
        GradeFeedback = string.Empty;
        StatusMessage = string.Empty;
        IsGradeDialogOpen = true;
    }

    private void GradeSkillSubmission()
    {
        if (SelectedSkillSubmission is not { IsGraded: false } submission)
            throw new InvalidOperationException("Không có bài kiểm tra kỹ năng đang chờ chấm.");
        if (!decimal.TryParse(GradeScore, NumberStyles.Number, CultureInfo.InvariantCulture,
                out var score) || score is < 0 or > 10)
        {
            StatusMessage = "Điểm phải nằm trong khoảng 0 đến 10.";
            return;
        }
        if (string.IsNullOrWhiteSpace(GradeFeedback))
        {
            StatusMessage = "Nhập nhận xét trước khi trả kết quả cho người làm bài.";
            return;
        }

        submission.Grade(score, GradeFeedback);
        IsGradeDialogOpen = false;
        StatusMessage = $"Đã chấm bài kỹ năng {submission.SkillName}: {submission.Status}.";
        OnPropertyChanged(nameof(PendingCount));
        OnPropertyChanged(nameof(HasNoSubmissions));
    }

    private void OnUserSkillSubmissionsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.NewItems is not null)
        {
            foreach (UserSkillAssessmentSubmission submission in args.NewItems)
                submission.PropertyChanged += OnUserSkillSubmissionChanged;
        }
        OnPropertyChanged(nameof(PendingCount));
        OnPropertyChanged(nameof(HasNoSubmissions));
    }

    private void OnUserSkillSubmissionChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(UserSkillAssessmentSubmission.IsGraded) or
            nameof(UserSkillAssessmentSubmission.Status))
        {
            OnPropertyChanged(nameof(PendingCount));
            OnPropertyChanged(nameof(SubmittedWork));
        }
    }

    private void GradeSubmission()
    {
        if (SelectedSubmission is not { IsGraded: false } submission)
            throw new InvalidOperationException("Không có bài nộp đang chờ chấm.");
        if (!submission.CanGrade)
        {
            StatusMessage = SubmissionFileReviewStatus;
            return;
        }
        if (!decimal.TryParse(GradeScore, NumberStyles.Number, CultureInfo.InvariantCulture,
                out var score) || score is < 0 or > 10)
        {
            StatusMessage = "Điểm phải nằm trong khoảng 0 đến 10.";
            return;
        }
        if (string.IsNullOrWhiteSpace(GradeFeedback))
        {
            StatusMessage = "Nhập nhận xét trước khi trả kết quả cho người làm bài.";
            return;
        }

        var index = Submissions.IndexOf(submission);
        if (index < 0)
            throw new InvalidOperationException("Không tìm thấy bài nộp trong danh sách.");
        var graded = submission with { Score = score, Feedback = GradeFeedback.Trim() };
        Submissions[index] = graded;
        SelectedSubmission = graded;
        IsGradeDialogOpen = false;
        StatusMessage = $"Đã chấm bài của {submission.UserName} và trả kết quả {score:0.##}/10 trong bản xem trước.";
        OnPropertyChanged(nameof(SubmittedWork));
        OnPropertyChanged(nameof(PendingCount));
    }
}
