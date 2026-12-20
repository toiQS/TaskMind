using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserAssessmentsViewModel : ViewModelBase
{
    private UserSkillAssessmentRequest? _activeRequest;
    private UserSkillAssessmentPaper? _activePaper;
    private UserSkillAssessmentSubmission? _activeSubmission;
    private bool _isExamOpen;
    private string _statusMessage = "Chọn yêu cầu kiểm tra từ danh mục Kỹ năng để bắt đầu.";

    public UserAssessmentsViewModel()
    {
        Submissions = UserSkillAssessmentStore.Submissions;
        SubmitCommand = new RelayCommand(_ => SubmitAssessment(), _ => CanSubmit);
    }
    public ObservableCollection<UserSkillAssessmentSubmission> Submissions { get; }
    public RelayCommand SubmitCommand { get; }
    public string DataNotice =>
        "API hỗ trợ danh sách và nộp bài đánh giá nhưng không có endpoint trả về câu hỏi/đáp án để làm bài.";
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
                              ActivePaper.Questions.All(question => question.SelectedOption is not null);

    public void BeginAssessment(UserSkillAssessmentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ActiveRequest = request;
        ActivePaper = null;
        ActiveSubmission = null;
        IsExamOpen = false;
        StatusMessage = DataNotice;
    }

    private void SubmitAssessment()
    {
        if (!CanSubmit || ActiveRequest is null || ActivePaper is null)
            return;

        var answerSummary = string.Join(
            Environment.NewLine,
            ActivePaper.Questions.Select((question, index) =>
                $"{index + 1}. {question.Prompt}{Environment.NewLine}   Trả lời: {question.SelectedOption}"));
        var submission = new UserSkillAssessmentSubmission(
            Guid.NewGuid(),
            ActiveRequest.Id,
            "Nguyễn Minh Anh",
            ActiveRequest.SkillName,
            ActiveRequest.Category,
            ActiveRequest.RequestType,
            ActiveRequest.TargetLevel,
            ActivePaper.Title,
            DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
            answerSummary);
        UserSkillAssessmentStore.Submissions.Insert(0, submission);
        ActiveSubmission = submission;
        IsExamOpen = false;
        StatusMessage = "Đã nộp bài. Kết quả sẽ hiển thị sau khi Admin chấm.";
    }

}
