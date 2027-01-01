using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.AssessmentGroups;

    /// <summary>Đề thi của một kỹ năng ở một cấp độ.</summary>
    public class TestPaper : EntityBase
    {
        public Guid SkillId { get; private set; }
        public Guid AuthorId { get; private set; }
        public SkillLevel Level { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public int DurationMinutes { get; private set; }
        /// <summary>Điểm đạt, tính theo phần trăm.</summary>
        public decimal PassPercent { get; private set; }
        public bool IsApproved { get; private set; }
        public bool HasAttempts { get; private set; }

        private readonly List<Question> _questions = new();
        public IReadOnlyCollection<Question> Questions => _questions.AsReadOnly();

        private TestPaper() { }

        public static ServiceResult<TestPaper> Create(Skill skill, Guid authorId, SkillLevel level,
            string title, int durationMinutes, decimal passPercent)
        {
            if (skill is null)
                return ServiceResult<TestPaper>.Failure("Không tìm thấy kỹ năng.");
            if (!skill.IsApproved || skill.Status != EntityStatus.Active)
                return ServiceResult<TestPaper>.Failure("Chỉ tạo được đề cho kỹ năng đã duyệt và còn hoạt động.");
            if (skill.ParentSkillId is not null)
                return ServiceResult<TestPaper>.Failure("Đề thi cấp độ phải gắn với kỹ năng chính.");
            if (authorId == Guid.Empty)
                return ServiceResult<TestPaper>.Failure("Người soạn đề không hợp lệ.");
            if (!Enum.IsDefined(level))
                return ServiceResult<TestPaper>.Failure("Cấp kỹ năng không hợp lệ.");
            if (string.IsNullOrWhiteSpace(title))
                return ServiceResult<TestPaper>.Failure("Tiêu đề không được để trống.");
            if (durationMinutes <= 0)
                return ServiceResult<TestPaper>.Failure("Thời gian làm bài phải lớn hơn 0.");
            if (passPercent <= 0 || passPercent > 100)
                return ServiceResult<TestPaper>.Failure("Điểm đạt phải trong khoảng (0, 100].");

            return ServiceResult<TestPaper>.Success(new TestPaper
            {
                SkillId = skill.Id,
                AuthorId = authorId,
                Level = level,
                Title = title.Trim(),
                DurationMinutes = durationMinutes,
                PassPercent = passPercent
            });
        }

        /// <summary>Thêm câu hỏi. Đáp án chỉ dùng cho câu trắc nghiệm.</summary>
        public ServiceResult AddQuestion(string content, QuestionType type, decimal points,
            IReadOnlyCollection<(string Content, bool IsCorrect)>? options = null)
        {
            var check = CheckEditable();
            if (!check.IsSuccess) return check;
            if (string.IsNullOrWhiteSpace(content))
                return ServiceResult.Failure("Nội dung câu hỏi không được để trống.");
            if (!Enum.IsDefined(type))
                return ServiceResult.Failure("Loại câu hỏi không hợp lệ.");
            if (points <= 0)
                return ServiceResult.Failure("Điểm câu hỏi phải lớn hơn 0.");

            if (type == QuestionType.MultipleChoice)
            {
                if (options is null || options.Count < 2 || !options.Any(o => o.IsCorrect))
                    return ServiceResult.Failure("Câu trắc nghiệm cần ít nhất 2 đáp án và 1 đáp án đúng.");
                if (options.Any(o => string.IsNullOrWhiteSpace(o.Content)))
                    return ServiceResult.Failure("Nội dung đáp án không được để trống.");
            }
            else if (options is { Count: > 0 })
                return ServiceResult.Failure("Chỉ câu trắc nghiệm mới có đáp án lựa chọn.");

            _questions.Add(Question.Create(Id, content.Trim(), type, points, options));
            MarkChanged();
            return ServiceResult.Success("Thêm câu hỏi thành công.");
        }

        public ServiceResult AddBranchQuestion(Skill branch, IReadOnlyDictionary<Guid, Skill> skills,
            string content, QuestionType type, decimal points,
            IReadOnlyCollection<(string Content, bool IsCorrect)>? options = null)
        {
            if (branch is null || branch.Id == SkillId || UserBranchSkill.RootOf(branch, skills) != SkillId)
                return ServiceResult.Failure("Nhánh không thuộc kỹ năng của đề.");
            var result = AddQuestion(content, type, points, options);
            if (result.IsSuccess) _questions[^1].BranchSkillId = branch.Id;
            return result;
        }

        public ServiceResult RemoveQuestion(Guid questionId)
        {
            var check = CheckEditable();
            if (!check.IsSuccess) return check;
            if (_questions.RemoveAll(q => q.Id == questionId) == 0)
                return ServiceResult.NotFound("Không tìm thấy câu hỏi.");

            MarkChanged();
            return ServiceResult.Success("Xóa câu hỏi thành công.");
        }

        internal ServiceResult Approve()
        {
            if (Status != EntityStatus.Active) return ServiceResult.Conflict("Đề không còn chờ duyệt.");
            if (IsApproved) return ServiceResult.Conflict("Đề đã được duyệt.");
            if (_questions.Count == 0) return ServiceResult.Failure("Đề chưa có câu hỏi.");

            IsApproved = true;
            MarkUpdated();
            return ServiceResult.Success("Duyệt đề thành công.");
        }

        internal ServiceResult Reject()
        {
            if (Status != EntityStatus.Active || IsApproved)
                return ServiceResult.Conflict("Chỉ từ chối được đề đang chờ duyệt.");
            return UpdateStatus(EntityStatus.Deleted);
        }

        internal void MarkAttempted()
        {
            if (HasAttempts) return;
            HasAttempts = true;
            MarkUpdated();
        }

        private ServiceResult CheckEditable()
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Conflict("Đề không còn sử dụng.");
            if (HasAttempts)
                return ServiceResult.Conflict("Đề đã có bài thi nên không được sửa.");
            return ServiceResult.Success();
        }

        // Đề bị sửa sau khi duyệt phải được duyệt lại
        private void MarkChanged()
        {
            IsApproved = false;
            MarkUpdated();
        }
    }
