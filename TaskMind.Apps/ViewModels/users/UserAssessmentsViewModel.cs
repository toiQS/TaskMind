using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserAssessmentsViewModel : ViewModelBase
{
    private UserSkillAssessmentRequest? _activeRequest;
    private UserSkillAssessmentPaper? _activePaper;
    private UserSkillAssessmentSubmission? _activeSubmission;
    private bool _isExamOpen;
    private string _statusMessage = "Chọn yêu cầu kiểm tra từ danh mục Kỹ năng để bắt đầu.";

    private static readonly UserSkillAssessmentPaper[] AssessmentBank =
    [
        CreatePaper("*", 1, "Kiểm tra nền tảng · Bài A",
            ("Khi học kỹ năng mới, cách phù hợp nhất là gì?", ["Đọc tài liệu và thực hành", "Bỏ qua ví dụ", "Chỉ ghi nhớ tên"], 0),
            ("Khi gặp lỗi, bước đầu tiên nên làm là gì?", ["Đọc thông báo lỗi", "Xóa toàn bộ dự án", "Đổi máy tính"], 0)),
        CreatePaper("*", 1, "Kiểm tra nền tảng · Bài B",
            ("Tài liệu kỹ thuật thường giúp ích điều gì?", ["Hiểu cách dùng công cụ", "Tăng tốc mạng", "Thay thế mọi kiểm thử"], 0),
            ("Làm thế nào để kiểm chứng kết quả thực hành?", ["Chạy thử và đối chiếu yêu cầu", "Đoán theo cảm giác", "Không cần kiểm tra"], 0)),
        CreatePaper("*", 2, "Kiểm tra cơ bản · Bài A",
            ("Một hàm nên có trách nhiệm như thế nào?", ["Tập trung vào một nhiệm vụ", "Làm mọi việc trong ứng dụng", "Không có đầu ra"], 0),
            ("Kiểm thử đơn vị thường tập trung vào đâu?", ["Một phần nhỏ có thể kiểm tra độc lập", "Toàn bộ mạng Internet", "Thiết kế logo"], 0)),
        CreatePaper("*", 2, "Kiểm tra cơ bản · Bài B",
            ("Kiểm soát phiên bản giúp ích điều gì?", ["Theo dõi lịch sử thay đổi", "Tự động sửa mọi lỗi", "Thay thế cơ sở dữ liệu"], 0),
            ("Khi sửa lỗi, nên làm gì sau khi thay đổi?", ["Chạy lại kiểm thử liên quan", "Xóa lịch sử", "Bỏ qua kết quả"], 0)),
        CreatePaper("*", 3, "Kiểm tra trung cấp · Bài A",
            ("Nguyên tắc tách trách nhiệm nhằm mục đích gì?", ["Giảm phụ thuộc và tăng khả năng bảo trì", "Gộp mọi lớp vào một tệp", "Bỏ kiểm thử"], 0),
            ("Khi API trả lỗi 400, thường cần kiểm tra gì?", ["Dữ liệu đầu vào", "Tốc độ GPU", "Tên nhánh Git"], 0)),
        CreatePaper("*", 3, "Kiểm tra trung cấp · Bài B",
            ("Một giao diện công khai ổn định nên hạn chế điều gì?", ["Thay đổi phá vỡ tương thích", "Tài liệu", "Kiểm thử"], 0),
            ("Dữ liệu nhạy cảm nên được xử lý thế nào?", ["Chỉ thu thập và chia sẻ theo quyền cần thiết", "Ghi vào log công khai", "Đưa vào URL"], 0)),
        CreatePaper("*", 4, "Kiểm tra nâng cao · Bài A",
            ("Khi tối ưu truy vấn chậm, nên bắt đầu từ đâu?", ["Đo đạc và xem kế hoạch thực thi", "Thêm chỉ mục cho mọi cột", "Tắt ràng buộc dữ liệu"], 0),
            ("Thiết kế hệ thống chịu lỗi cần ưu tiên gì?", ["Xác định điểm lỗi và chiến lược phục hồi", "Tăng số lượng nút vô hạn", "Tắt giám sát"], 0)),
        CreatePaper("*", 4, "Kiểm tra nâng cao · Bài B",
            ("Khi thay đổi schema lớn, cách triển khai an toàn là gì?", ["Lập kế hoạch tương thích và migration", "Sửa trực tiếp dữ liệu production", "Không sao lưu"], 0),
            ("Khi nhiều dịch vụ phụ thuộc nhau, nên làm gì?", ["Xác định hợp đồng và xử lý timeout", "Giả định mạng luôn ổn định", "Bỏ logging"], 0)),
        CreatePaper("*", 5, "Kiểm tra chuyên gia · Bài A",
            ("Đánh đổi kiến trúc nên được quyết định dựa trên điều gì?", ["Yêu cầu, rủi ro và số liệu vận hành", "Sở thích cá nhân duy nhất", "Công nghệ mới nhất"], 0),
            ("Khi xử lý sự cố production, ưu tiên đầu tiên là gì?", ["Giảm tác động và khôi phục dịch vụ", "Tìm người để quy trách nhiệm", "Xóa log"], 0)),
        CreatePaper("*", 5, "Kiểm tra chuyên gia · Bài B",
            ("Thay đổi hệ thống quan trọng nên được xác nhận bằng gì?", ["Thử nghiệm, quan sát và phương án rollback", "Cam kết miệng", "Chỉ một lần build"], 0),
            ("Đánh giá hiệu năng nên dựa trên gì?", ["Chỉ số đại diện cho tải và người dùng thực tế", "Một lần chạy ngẫu nhiên", "Kích thước mã nguồn"], 0)),
        CreatePaper("C#", 5, "C# · Chuyên gia",
            ("Tại sao nên dùng CancellationToken trong thao tác async có thể hủy?", ["Cho phép truyền tín hiệu hủy qua các lớp", "Tự động tạo transaction", "Thay thế exception"], 0),
            ("Immutable data thường có lợi ích nào?", ["Giảm thay đổi trạng thái ngoài ý muốn", "Đảm bảo không có lỗi logic", "Tự động mã hóa dữ liệu"], 0)),
        CreatePaper(".NET", 5, ".NET · Chuyên gia",
            ("Trong DI, lifetime Scoped thường phù hợp với điều gì?", ["Phạm vi một request/đơn vị công việc", "Toàn bộ thời gian chạy bất kể phạm vi", "Mỗi lần gọi property"], 0),
            ("Khi xử lý exception trong ứng dụng, nên làm gì?", ["Ghi nhận ngữ cảnh và xử lý tại ranh giới phù hợp", "Bắt mọi lỗi rồi bỏ qua", "Trả về dữ liệu thành công giả"], 0)),
        CreatePaper("SQL", 4, "SQL · Nâng cao",
            ("Index có thể gây đánh đổi nào?", ["Tăng chi phí ghi và dung lượng lưu trữ", "Luôn làm mọi truy vấn nhanh hơn", "Loại bỏ khóa ngoại"], 0),
            ("Transaction giúp đảm bảo điều gì?", ["Nhóm thay đổi dữ liệu theo tính chất ACID", "Tăng kích thước bảng", "Tạo backup tự động"], 0))
    ];

    public UserAssessmentsViewModel()
    {
        Submissions = UserSkillAssessmentStore.Submissions;
        SubmitCommand = new RelayCommand(_ => SubmitAssessment(), _ => CanSubmit);
    }

    public ObservableCollection<UserSkillAssessmentSubmission> Submissions { get; }
    public RelayCommand SubmitCommand { get; }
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
        var candidates = AssessmentBank.Where(paper =>
            paper.Level == request.TargetLevel &&
            string.Equals(paper.SkillName, request.SkillName, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (candidates.Length == 0)
        {
            candidates = AssessmentBank.Where(paper =>
                paper.Level == request.TargetLevel && paper.SkillName == "*").ToArray();
        }
        if (candidates.Length == 0)
        {
            ActiveRequest = request;
            ActivePaper = null;
            IsExamOpen = false;
            StatusMessage = $"Chưa có bài kiểm tra phù hợp cho {request.SkillName} · cấp {request.TargetLevel}.";
            return;
        }

        ActiveRequest = request;
        ActivePaper = candidates[Random.Shared.Next(candidates.Length)];
        ActiveSubmission = null;
        IsExamOpen = true;
        StatusMessage = $"Đã chọn ngẫu nhiên bài kiểm tra cho {request.SkillName} · cấp {request.TargetLevel}.";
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

    private static UserSkillAssessmentPaper CreatePaper(
        string skillName,
        int level,
        string title,
        params (string Prompt, string[] Options, int CorrectIndex)[] questions) =>
        new(
            skillName,
            level,
            title,
            questions.Select(question => new UserSkillAssessmentQuestion(
                question.Prompt,
                question.Options.Select(option => new UserSkillAssessmentOption(option)),
                question.CorrectIndex)).ToArray());
}

