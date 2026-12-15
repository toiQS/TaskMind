using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Net.Http;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminAssessmentsViewModel : ViewModelBase
{
    private readonly AssessmentApiService _assessmentApi = AssessmentApiService.Shared;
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

    public AdminAssessmentsViewModel()
    {
        Skills = ["C#", ".NET", "SQL", "Python", "Giao tiếp"];
        SkillLevels = ["Mới bắt đầu", "Cơ bản", "Trung cấp", "Nâng cao", "Chuyên gia"];
        QuestionTypes = ["Đúng / Sai", "Tự luận", "Tệp mã nguồn", "Trắc nghiệm"];
        _selectedSkill = Skills[0];
        _selectedSkillLevel = SkillLevels[1];
        _selectedQuestionType = QuestionTypes[0];
        Papers = [];
        Submissions = [];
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
        LoadServerAssessments();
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
        "DỮ LIỆU TỪ API · Danh sách bài và bài nộp được tải từ máy chủ. Chỉ Admin hệ thống được quản lý/chấm bài.";
    public string AssignmentNotice =>
        "API chưa lưu nhãn kỹ năng/cấp độ hoặc cơ chế giao ngẫu nhiên; kết quả bên dưới chỉ lọc tiêu đề bài đang hoạt động.";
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
        StatusMessage =
            "Chưa thể tạo bài: API yêu cầu chọn chủ sở hữu công ty/trường và chỉ hỗ trợ câu hỏi trắc nghiệm 4 lựa chọn; màn hình chưa cung cấp chủ sở hữu.";
    }

    private void PreviewRandomAssignment()
    {
        var activePapers = Papers.Where(paper =>
            paper.IsActive &&
            paper.Title.Contains(SelectedSkill, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (activePapers.Length == 0)
        {
            RandomAssignmentStatus =
                $"Không tìm thấy tiêu đề bài đang hoạt động khớp “{SelectedSkill}”. API không cung cấp nhãn kỹ năng/cấp độ.";
            return;
        }

        var selected = activePapers[Random.Shared.Next(activePapers.Length)];
        RandomAssignmentStatus =
            $"Bài máy chủ có tiêu đề khớp: “{selected.Title}”. Không có API giao ngẫu nhiên hoặc metadata cấp độ.";
    }

    private void TogglePaperStatus(object? parameter)
    {
        if (parameter is not AdminAssessmentPaper paper)
            throw new ArgumentException("Bài kiểm tra cần cập nhật không hợp lệ.", nameof(parameter));

        StatusMessage = "API chưa có thao tác bật/tắt trạng thái bài kiểm tra; không có thay đổi nào được lưu.";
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

        GradeSkillSubmissionOnServer(submission, score, GradeFeedback.Trim());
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

        GradeSubmissionOnServer(submission, score);
    }

    private async void LoadServerAssessments()
    {
        try
        {
            var papers = await _assessmentApi.ListManagedPapersAsync();
            foreach (var paperSummary in papers)
            {
                var paper = await _assessmentApi.GetPaperAsync(paperSummary.Id)
                    ?? throw new TaskMindApiException($"API không trả về bài {paperSummary.Id}.");
                Papers.Add(new AdminAssessmentPaper(
                    paper.Id,
                    paper.Title,
                    "—",
                    "—",
                    paper.DurationMinutes,
                    paper.Questions.Select(question => new AdminAssessmentQuestion(
                        "Trắc nghiệm",
                        question.Prompt,
                        string.Join("; ", question.Options),
                        question.Points)).ToArray(),
                    true));

                var summaries = await _assessmentApi.ListPaperSubmissionsAsync(paper.Id);
                foreach (var summary in summaries.Where(item => item.Status is "Submitted" or "Graded"))
                {
                    var detail = await _assessmentApi.GetSubmissionAsync(summary.Id);
                    if (detail is null)
                        continue;
                    var answerSummary = string.Join(
                        Environment.NewLine,
                        detail.Answers.Select((answer, index) =>
                            $"{index + 1}. {answer.Prompt}{Environment.NewLine}   Trả lời: {answer.SelectedOption}"));
                    Submissions.Add(new AdminAssessmentSubmission(
                        detail.Id,
                        $"User {detail.UserId.ToString("N")[..8]}",
                        detail.TestPaperTitle,
                        "—",
                        "—",
                        detail.SubmittedAtUtc?.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.CurrentCulture)
                            ?? "Chưa nộp",
                        answerSummary,
                        detail.Score));
                }
            }

            OnPropertyChanged(nameof(PaperCount));
            OnPropertyChanged(nameof(SubmittedWork));
            OnPropertyChanged(nameof(PendingCount));
            OnPropertyChanged(nameof(HasNoSubmissions));
            StatusMessage = $"Đã tải {Papers.Count} bài và {Submissions.Count} bài nộp từ API.";
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể tải dữ liệu quản lý đánh giá: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            StatusMessage = $"Không thể kết nối API đánh giá: {exception.Message}";
        }
    }

    private async void GradeSubmissionOnServer(AdminAssessmentSubmission submission, decimal score)
    {
        try
        {
            var result = await _assessmentApi.GradeSubmissionAsync(submission.Id, score)
                ?? throw new TaskMindApiException("API không xác nhận điểm đã lưu.");
            var index = Submissions.IndexOf(submission);
            if (index < 0)
                return;
            var graded = submission with { Score = result.Score };
            Submissions[index] = graded;
            SelectedSubmission = graded;
            IsGradeDialogOpen = false;
            StatusMessage =
                $"Đã lưu điểm {result.Score:0.##}/10 trên máy chủ. API không có trường lưu nhận xét chấm bài.";
            OnPropertyChanged(nameof(SubmittedWork));
            OnPropertyChanged(nameof(PendingCount));
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể lưu điểm: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            StatusMessage = $"Không thể kết nối API để lưu điểm: {exception.Message}";
        }
    }

    private async void GradeSkillSubmissionOnServer(
        UserSkillAssessmentSubmission submission,
        decimal score,
        string feedback)
    {
        try
        {
            var result = await _assessmentApi.GradeSubmissionAsync(submission.Id, score)
                ?? throw new TaskMindApiException("API không xác nhận điểm đã lưu.");
            submission.Grade(score, feedback);
            IsGradeDialogOpen = false;
            StatusMessage = result.Score.HasValue
                ? $"Đã lưu điểm {result.Score:0.##}/10 trên máy chủ. Nhận xét chỉ hiển thị cục bộ vì API không lưu nhận xét."
                : "Máy chủ đã nhận điểm. API không có trường lưu nhận xét chấm bài.";
            OnPropertyChanged(nameof(PendingCount));
            OnPropertyChanged(nameof(HasNoSubmissions));
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể lưu điểm kỹ năng: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            StatusMessage = $"Không thể kết nối API để lưu điểm kỹ năng: {exception.Message}";
        }
    }
}
