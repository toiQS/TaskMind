using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.AssessmentGroups;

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
