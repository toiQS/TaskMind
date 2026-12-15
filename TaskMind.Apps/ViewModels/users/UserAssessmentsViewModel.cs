using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserAssessmentsViewModel : ViewModelBase
{
    private readonly AssessmentApiService _assessmentApi = AssessmentApiService.Shared;
    private UserSkillAssessmentRequest? _activeRequest;
    private UserSkillAssessmentPaper? _activePaper;
    private UserSkillAssessmentSubmission? _activeSubmission;
    private AssessmentApiPaper? _activeApiPaper;
    private AssessmentApiSubmission? _activeApiSubmission;
    private bool _isExamOpen;
    private string _statusMessage = "Chọn yêu cầu kiểm tra từ danh mục Kỹ năng để bắt đầu.";

    public UserAssessmentsViewModel()
    {
        Submissions = [];
        SubmitCommand = new AsyncRelayCommand(SubmitAssessmentAsync, () => CanSubmit);
        LoadSubmissions();
    }

    public ObservableCollection<UserSkillAssessmentSubmission> Submissions { get; }
    public AsyncRelayCommand SubmitCommand { get; }
    public UserSkillAssessmentRequest? ActiveRequest
    {
        get => _activeRequest;
        private set
        {
            if (SetProperty(ref _activeRequest, value))
                OnPropertyChanged(nameof(HasActiveRequest));
        }
    }
    public UserSkillAssessmentPaper? ActivePaper
    {
        get => _activePaper;
        private set => SetProperty(ref _activePaper, value);
    }
    public UserSkillAssessmentSubmission? ActiveSubmission
    {
        get => _activeSubmission;
        private set
        {
            if (SetProperty(ref _activeSubmission, value))
                OnPropertyChanged(nameof(HasActiveSubmission));
        }
    }
    public bool IsExamOpen
    {
        get => _isExamOpen;
        private set
        {
            if (SetProperty(ref _isExamOpen, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
    public bool HasActiveRequest => ActiveRequest is not null;
    public bool HasActiveSubmission => ActiveSubmission is not null;
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }
    private bool CanSubmit => IsExamOpen && ActivePaper is not null &&
                              _activeApiPaper is not null && _activeApiSubmission is not null &&
                              ActivePaper.Questions.All(question => question.SelectedOption is not null);

    public async void BeginAssessment(UserSkillAssessmentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ActiveRequest = request;
        ActivePaper = null;
        ActiveSubmission = null;
        _activeApiPaper = null;
        _activeApiSubmission = null;
        IsExamOpen = false;
        StatusMessage = "Đang tìm bài kiểm tra trên máy chủ…";

        try
        {
            var papers = await _assessmentApi.ListAvailablePapersAsync();
            var candidates = papers.Where(paper =>
                paper.Title.Contains(request.SkillName, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (candidates.Length == 0)
            {
                StatusMessage =
                    $"Không tìm thấy bài đang hoạt động có tên khớp kỹ năng “{request.SkillName}”. API hiện không cung cấp nhãn kỹ năng/cấp độ để ghép bài khác.";
                return;
            }

            var selected = candidates[Random.Shared.Next(candidates.Length)];
            var paper = await _assessmentApi.GetPaperAsync(selected.Id)
                ?? throw new TaskMindApiException("API không trả về nội dung bài kiểm tra.");
            if (paper.Questions.Count == 0)
            {
                StatusMessage = $"Bài “{paper.Title}” chưa có câu hỏi trên máy chủ.";
                return;
            }

            var submission = await _assessmentApi.CreateSubmissionAsync(paper.Id)
                ?? throw new TaskMindApiException("API không xác nhận việc tạo bài làm.");
            _activeApiPaper = paper;
            _activeApiSubmission = submission;
            ActivePaper = new UserSkillAssessmentPaper(
                request.SkillName,
                request.TargetLevel,
                paper.Title,
                paper.Questions.Select(question => new UserSkillAssessmentQuestion(
                    question.Prompt,
                    question.Options.Select(option => new UserSkillAssessmentOption(option)),
                    -1)).ToArray());
            IsExamOpen = true;
            StatusMessage =
                $"Đã tải bài “{paper.Title}” và tạo lượt làm bài trên máy chủ. API không lưu cấp độ kỹ năng của bài.";
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể bắt đầu bài kiểm tra: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            StatusMessage = $"Không thể kết nối API bài kiểm tra: {exception.Message}";
        }
    }

    private async Task SubmitAssessmentAsync()
    {
        if (!CanSubmit || ActiveRequest is null || ActivePaper is null ||
            _activeApiPaper is null || _activeApiSubmission is null)
            return;

        try
        {
            var answers = ActivePaper.Questions.Select((question, index) =>
            {
                var options = question.Options.Select(option => option.Text).ToArray();
                var selectedIndex = Array.FindIndex(options, option =>
                    string.Equals(option, question.SelectedOption, StringComparison.Ordinal));
                return new AssessmentApiAnswerRequest(
                    _activeApiPaper.Questions.ElementAt(index).Id,
                    selectedIndex);
            }).ToArray();

            await _assessmentApi.SaveAnswersAsync(_activeApiSubmission.Id, answers);
            var submitted = await _assessmentApi.SubmitSubmissionAsync(_activeApiSubmission.Id)
                ?? throw new TaskMindApiException("API không xác nhận việc nộp bài.");
            var answerSummary = string.Join(
                Environment.NewLine,
                ActivePaper.Questions.Select((question, index) =>
                    $"{index + 1}. {question.Prompt}{Environment.NewLine}   Trả lời: {question.SelectedOption}"));
            var submission = new UserSkillAssessmentSubmission(
                submitted.Id,
                ActiveRequest.Id,
                "Tài khoản hiện tại",
                ActiveRequest.SkillName,
                ActiveRequest.Category,
                ActiveRequest.RequestType,
                ActiveRequest.TargetLevel,
                submitted.TestPaperTitle,
                submitted.SubmittedAtUtc?.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.CurrentCulture)
                    ?? "Đã nộp",
                answerSummary);

            Submissions.Insert(0, submission);
            ActiveSubmission = submission;
            _activeApiSubmission = submitted;
            IsExamOpen = false;
            StatusMessage = submitted.IsGraded
                ? $"Máy chủ đã nhận bài và chấm tự động: {submitted.Score:0.##}/10."
                : "Máy chủ đã nhận bài. Kết quả sẽ hiển thị sau khi được chấm.";
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể nộp bài: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            StatusMessage = $"Không thể kết nối API khi nộp bài: {exception.Message}";
        }
    }

    private async void LoadSubmissions()
    {
        try
        {
            var summaries = await _assessmentApi.ListMySubmissionsAsync();
            var submissions = new List<UserSkillAssessmentSubmission>();
            foreach (var summary in summaries)
            {
                var detail = await _assessmentApi.GetSubmissionAsync(summary.Id);
                var answerSummary = detail is null
                    ? string.Empty
                    : string.Join(Environment.NewLine, detail.Answers.Select((answer, index) =>
                        $"{index + 1}. {answer.Prompt}{Environment.NewLine}   Trả lời: {answer.SelectedOption}"));
                submissions.Add(new UserSkillAssessmentSubmission(
                    summary.Id,
                    Guid.Empty,
                    "Tài khoản hiện tại",
                    detail?.TestPaperTitle ?? "Bài kiểm tra",
                    string.Empty,
                    string.Empty,
                    0,
                    detail?.TestPaperTitle ?? "Bài kiểm tra",
                    summary.SubmittedAtUtc?.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.CurrentCulture)
                        ?? "Chưa nộp",
                    answerSummary));
            }

            foreach (var submission in submissions.OrderByDescending(item => item.SubmittedAt))
                Submissions.Add(submission);
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể tải lịch sử bài kiểm tra: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            StatusMessage = $"Không thể kết nối API để tải lịch sử bài kiểm tra: {exception.Message}";
        }
    }
}
