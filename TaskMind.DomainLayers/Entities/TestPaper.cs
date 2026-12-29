using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities
{
    public enum QuestionType { MultipleChoice, Essay, FileUpload }

    public enum AttemptStatus { InProgress, Submitted, Graded }
}

namespace TaskMind.DomainLayers.Entities
{
    #region test paper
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

    /// <summary>Câu hỏi trong đề thi.</summary>
    public class Question : EntityBase
    {
        public Guid TestPaperId { get; private set; }
        public string Content { get; private set; } = string.Empty;
        public QuestionType Type { get; private set; }
        public decimal Points { get; private set; }
        /// <summary>null là câu chung; có giá trị là câu của một nhánh.</summary>
        public Guid? BranchSkillId { get; internal set; }

        private readonly List<AnswerOption> _options = new();
        public IReadOnlyCollection<AnswerOption> Options => _options.AsReadOnly();

        private Question() { }

        internal static Question Create(Guid testPaperId, string content, QuestionType type, decimal points,
            IReadOnlyCollection<(string Content, bool IsCorrect)>? options)
        {
            var question = new Question { TestPaperId = testPaperId, Content = content, Type = type, Points = points };
            foreach (var option in options ?? Array.Empty<(string, bool)>())
                question._options.Add(AnswerOption.Create(question.Id, option.Content.Trim(), option.IsCorrect));
            return question;
        }
    }

    /// <summary>Đáp án lựa chọn của câu trắc nghiệm.</summary>
    public class AnswerOption : EntityBase
    {
        public Guid QuestionId { get; private set; }
        public string Content { get; private set; } = string.Empty;
        public bool IsCorrect { get; private set; }

        private AnswerOption() { }

        internal static AnswerOption Create(Guid questionId, string content, bool isCorrect) =>
            new() { QuestionId = questionId, Content = content, IsCorrect = isCorrect };
    }
    #endregion

    #region test attempt
    /// <summary>Một lượt làm bài của người dùng.</summary>
    public class TestAttempt : EntityBase
    {
        public Guid UserId { get; private set; }
        public Guid TestPaperId { get; private set; }
        public TestPaper TestPaper { get; private set; } = null!;
        public AttemptStatus Progress { get; private set; }
        public DateTime DeadlineUtc { get; private set; }
        public decimal? ScorePercent { get; private set; }
        public bool? IsPassed { get; private set; }
        public bool IsResultApplied { get; private set; }

        private readonly List<AttemptAnswer> _answers = new();
        public IReadOnlyCollection<AttemptAnswer> Answers => _answers.AsReadOnly();

        /// <summary>Các nhánh được đánh dấu lúc bắt đầu thi.</summary>
        public List<Guid> BranchSkillIds { get; private set; } = new();
        private IEnumerable<Question> Questions => TestPaper.Questions
            .Where(q => q.BranchSkillId is not { } id || BranchSkillIds.Contains(id));

        private TestAttempt() { }

        /// <summary>Bắt đầu làm bài: đúng cấp hiện tại (thi lại) hoặc cấp kế tiếp.</summary>
        public static ServiceResult<TestAttempt> Start(User user, TestPaper testPaper, DateTime nowUtc,
            IEnumerable<UserBranchSkill>? branches = null)
        {
            if (user is null || user.Status != EntityStatus.Active)
                return ServiceResult<TestAttempt>.Failure("Tài khoản không hoạt động.");
            if (testPaper is null || testPaper.Status != EntityStatus.Active || !testPaper.IsApproved)
                return ServiceResult<TestAttempt>.Failure("Đề thi chưa được duyệt hoặc không còn sử dụng.");

            var current = user.Skills.FirstOrDefault(s => s.SkillId == testPaper.SkillId);
            var allowed = current is null
                ? testPaper.Level == SkillLevel.Beginner
                : testPaper.Level == current.Level
                  || (current.Level != SkillLevel.Expert && testPaper.Level == current.Level.Next());
            if (!allowed)
                return ServiceResult<TestAttempt>.Failure("Cấp độ của đề không phù hợp với cấp hiện tại.");

            if (testPaper.Questions.All(q => q.BranchSkillId is not null))
                return ServiceResult<TestAttempt>.Failure("Đề chưa có câu hỏi chung.");
            testPaper.MarkAttempted();
            return ServiceResult<TestAttempt>.Success(new TestAttempt
            {
                UserId = user.Id,
                TestPaperId = testPaper.Id,
                TestPaper = testPaper,
                BranchSkillIds = (branches ?? Enumerable.Empty<UserBranchSkill>())
                    .Where(b => b.UserId == user.Id && b.RootSkillId == testPaper.SkillId && b.IsMarkedForTest)
                    .Select(b => b.SkillId).ToList(),
                Progress = AttemptStatus.InProgress,
                DeadlineUtc = nowUtc.AddMinutes(testPaper.DurationMinutes)
            });
        }

        public ServiceResult AnswerChoice(Guid questionId, IReadOnlyCollection<Guid> optionIds, DateTime nowUtc)
        {
            var check = CheckCanAnswer(questionId, QuestionType.MultipleChoice, nowUtc, out var question);
            if (!check.IsSuccess) return check;
            if (optionIds is null || optionIds.Count == 0 ||
                optionIds.Any(id => question!.Options.All(o => o.Id != id)))
                return ServiceResult.Failure("Đáp án chọn không hợp lệ.");

            Save(AttemptAnswer.Choice(Id, questionId, optionIds.Distinct().ToList()));
            return ServiceResult.Success();
        }

        public ServiceResult AnswerEssay(Guid questionId, string text, DateTime nowUtc)
        {
            var check = CheckCanAnswer(questionId, QuestionType.Essay, nowUtc, out _);
            if (!check.IsSuccess) return check;
            if (string.IsNullOrWhiteSpace(text))
                return ServiceResult.Failure("Câu trả lời không được để trống.");

            Save(AttemptAnswer.Essay(Id, questionId, text.Trim()));
            return ServiceResult.Success();
        }

        /// <summary>Gắn tệp đã tải lên kho lưu trữ (vd: Google Drive).</summary>
        public ServiceResult AnswerFile(Guid questionId, string fileId, string fileName, DateTime nowUtc)
        {
            var check = CheckCanAnswer(questionId, QuestionType.FileUpload, nowUtc, out _);
            if (!check.IsSuccess) return check;
            if (string.IsNullOrWhiteSpace(fileId) || string.IsNullOrWhiteSpace(fileName))
                return ServiceResult.Failure("Thông tin tệp không hợp lệ.");

            Save(AttemptAnswer.File(Id, questionId, fileId, fileName));
            return ServiceResult.Success();
        }

        /// <summary>Nộp bài. Trắc nghiệm được chấm tự động; quá giờ vẫn nộp được phần đã lưu.</summary>
        public ServiceResult Submit()
        {
            if (Progress != AttemptStatus.InProgress)
                return ServiceResult.Conflict("Bài đã được nộp.");

            foreach (var answer in _answers)
            {
                var question = Questions.First(q => q.Id == answer.QuestionId);
                if (question.Type != QuestionType.MultipleChoice) continue;

                var correct = question.Options.Where(o => o.IsCorrect).Select(o => o.Id);
                answer.SetScore(correct.ToHashSet().SetEquals(answer.SelectedOptionIds) ? question.Points : 0);
            }

            Progress = AttemptStatus.Submitted;
            CompleteIfFullyGraded();
            MarkUpdated();
            return ServiceResult.Success("Nộp bài thành công.");
        }

        /// <summary>Chấm câu tự luận hoặc câu nộp tệp.</summary>
        internal ServiceResult Grade(Guid questionId, decimal score)
        {
            if (Progress != AttemptStatus.Submitted)
                return ServiceResult.Conflict("Bài không ở trạng thái chờ chấm.");

            var answer = _answers.FirstOrDefault(a => a.QuestionId == questionId);
            if (answer is null)
                return ServiceResult.NotFound("Không tìm thấy câu trả lời.");

            var question = Questions.First(q => q.Id == questionId);
            if (question.Type == QuestionType.MultipleChoice)
                return ServiceResult.Failure("Câu trắc nghiệm được chấm tự động.");
            if (score < 0 || score > question.Points)
                return ServiceResult.Failure("Điểm không hợp lệ.");

            answer.SetScore(score);
            CompleteIfFullyGraded();
            MarkUpdated();
            return ServiceResult.Success("Chấm điểm thành công.");
        }

        internal void MarkResultApplied()
        {
            IsResultApplied = true;
            MarkUpdated();
        }

        // Câu bỏ trống không có bản ghi nên được tính 0 điểm
        private void CompleteIfFullyGraded()
        {
            if (_answers.Any(a => a.Score is null)) return;

            var total = Questions.Sum(q => q.Points);
            var score = _answers.Sum(a => a.Score!.Value) * 100 / total;
            ScorePercent = score;
            IsPassed = score >= TestPaper.PassPercent;
            Progress = AttemptStatus.Graded;
        }

        private ServiceResult CheckCanAnswer(Guid questionId, QuestionType type, DateTime nowUtc, out Question? question)
        {
            question = Questions.FirstOrDefault(q => q.Id == questionId);
            if (Progress != AttemptStatus.InProgress)
                return ServiceResult.Conflict("Bài đã được nộp.");
            if (nowUtc > DeadlineUtc)
                return ServiceResult.Failure("Đã hết thời gian làm bài.");
            if (question is null)
                return ServiceResult.NotFound("Không tìm thấy câu hỏi.");
            if (question.Type != type)
                return ServiceResult.Failure("Kiểu trả lời không khớp với câu hỏi.");
            return ServiceResult.Success();
        }

        private void Save(AttemptAnswer answer)
        {
            _answers.RemoveAll(a => a.QuestionId == answer.QuestionId);
            _answers.Add(answer);
            MarkUpdated();
        }
    }

    /// <summary>Câu trả lời cho một câu hỏi trong lượt làm bài.</summary>
    public class AttemptAnswer : EntityBase
    {
        public Guid AttemptId { get; private set; }
        public Guid QuestionId { get; private set; }
        public List<Guid> SelectedOptionIds { get; private set; } = new();
        public string? Text { get; private set; }
        public string? FileId { get; private set; }
        public string? FileName { get; private set; }
        public decimal? Score { get; private set; }

        private AttemptAnswer() { }

        internal static AttemptAnswer Choice(Guid attemptId, Guid questionId, List<Guid> optionIds) =>
            new() { AttemptId = attemptId, QuestionId = questionId, SelectedOptionIds = optionIds };

        internal static AttemptAnswer Essay(Guid attemptId, Guid questionId, string text) =>
            new() { AttemptId = attemptId, QuestionId = questionId, Text = text };

        internal static AttemptAnswer File(Guid attemptId, Guid questionId, string fileId, string fileName) =>
            new() { AttemptId = attemptId, QuestionId = questionId, FileId = fileId, FileName = fileName };

        internal void SetScore(decimal score) => Score = score;
    }
    #endregion
}