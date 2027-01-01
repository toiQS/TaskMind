using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

    /// <summary>
    /// Khóa đào tạo nội bộ công ty. Phân quyền nằm ở CompanyTraining.
    /// </summary>
    public class CompanyTrainingCourse : EntityBase
    {
        public Guid CompanyId { get; private set; }
        public Guid TrainerUserId { get; private set; }
        public Guid SkillId { get; private set; }
        public SkillLevel TargetLevel { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public string Content { get; private set; } = string.Empty;
        public DateTime DueAtUtc { get; private set; }
        public CourseStatus Progress { get; private set; }
        public string? ReturnReason { get; private set; }

        /// <summary>Nơi lưu mã nguồn của các dự án training trong khóa.</summary>
        public ProjectStorageProvider StorageProvider { get; private set; }
        public string StorageRootRef { get; private set; } = string.Empty;

        private readonly List<CompanyCourseLesson> _lessons = new();
        public IReadOnlyCollection<CompanyCourseLesson> Lessons => _lessons.AsReadOnly();

        private readonly List<CompanyCourseTest> _tests = new();
        public IReadOnlyCollection<CompanyCourseTest> Tests => _tests.AsReadOnly();

        private readonly List<CompanyEnrollment> _enrollments = new();
        public IReadOnlyCollection<CompanyEnrollment> Enrollments => _enrollments.AsReadOnly();

        [NotMapped]
        public bool IsFinished => Progress is CourseStatus.Closed or CourseStatus.Cancelled;

        [NotMapped]
        public decimal PassRatePercent => _enrollments.Count == 0 ? 0
            : _enrollments.Count(e => e.Progress == EnrollmentStatus.Passed) * 100m / _enrollments.Count;

        private CompanyTrainingCourse() { }

        #region lập và duyệt
        internal static ServiceResult<CompanyTrainingCourse> Create(Guid companyId,
            Guid trainerUserId, Skill skill, SkillLevel targetLevel, string title, string content, DateTime dueAtUtc)
        {
            if (skill is null || !skill.IsApproved || skill.Status != EntityStatus.Active)
                return ServiceResult<CompanyTrainingCourse>.Failure("Kỹ năng phải được duyệt và còn hoạt động.");
            if (skill.ParentSkillId is not null)
                return ServiceResult<CompanyTrainingCourse>.Failure("Khóa đào tạo phải gắn với kỹ năng chính.");
            if (!Enum.IsDefined(targetLevel))
                return ServiceResult<CompanyTrainingCourse>.Failure("Cấp mục tiêu không hợp lệ.");

            var course = new CompanyTrainingCourse
            {
                CompanyId = companyId,
                TrainerUserId = trainerUserId,
                SkillId = skill.Id,
                TargetLevel = targetLevel
            };
            var result = course.Update(title, content, dueAtUtc);
            return result.IsSuccess
                ? ServiceResult<CompanyTrainingCourse>.Success(course)
                : ServiceResult<CompanyTrainingCourse>.Failure(result.Message);
        }

        internal ServiceResult Update(string title, string content, DateTime dueAtUtc)
        {
            if (Progress != CourseStatus.Draft)
                return ServiceResult.Conflict("Chỉ sửa được khóa ở trạng thái nháp.");
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
                return ServiceResult.Failure("Tiêu đề và nội dung không được để trống.");
            if (dueAtUtc <= DateTime.UtcNow)
                return ServiceResult.Failure("Hạn hoàn thành phải ở tương lai.");

            Title = title.Trim();
            Content = content.Trim();
            DueAtUtc = dueAtUtc;
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal ServiceResult SubmitForApproval()
        {
            if (_lessons.Count == 0 || !_tests.Any(t => t.IsFinal))
                return ServiceResult.Failure("Khóa cần ít nhất một bài hướng dẫn và một bài test cuối khóa.");
            return Move(CourseStatus.Draft, CourseStatus.PendingApproval);
        }

        internal ServiceResult Approve()
        {
            var result = Move(CourseStatus.PendingApproval, CourseStatus.Open);
            if (result.IsSuccess) ReturnReason = null;
            return result;
        }

        internal ServiceResult Return(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason)) return ServiceResult.Failure("Phải nêu lý do trả lại.");
            var result = Move(CourseStatus.PendingApproval, CourseStatus.Draft);
            if (result.IsSuccess) ReturnReason = reason.Trim();
            return result;
        }

        internal ServiceResult Cancel()
        {
            var check = CanCancel();
            if (!check.IsSuccess) return check;
            Progress = CourseStatus.Cancelled;
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal ServiceResult CanCancel() =>
            IsFinished ? ServiceResult.Conflict("Khóa đã kết thúc.") : ServiceResult.Success();

        internal ServiceResult CanClose()
        {
            if (_enrollments.Any(e => e.HasPendingAttempt))
                return ServiceResult.Conflict("Còn bài thi chưa có kết quả.");
            return Progress == CourseStatus.Open
                ? ServiceResult.Success()
                : ServiceResult.Conflict("Trạng thái khóa không phù hợp.");
        }

        internal ServiceResult Close()
        {
            var check = CanClose();
            if (!check.IsSuccess) return check;
            return Move(CourseStatus.Open, CourseStatus.Closed);
        }

        internal ServiceResult ChangeTrainer(Guid trainerUserId)
        {
            if (IsFinished) return ServiceResult.Conflict("Khóa đã kết thúc.");
            if (FindEnrollment(trainerUserId) is not null)
                return ServiceResult.Conflict("Người phụ trách mới đang là học viên của khóa.");
            TrainerUserId = trainerUserId;
            MarkUpdated();
            return ServiceResult.Success();
        }
        #endregion

        #region bài hướng dẫn
        internal ServiceResult AddLesson(string title, string content, string? fileId)
        {
            if (Progress != CourseStatus.Draft)
                return ServiceResult.Conflict("Chỉ sửa được bài hướng dẫn khi khóa còn nháp.");
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
                return ServiceResult.Failure("Tiêu đề và nội dung không được để trống.");

            var order = _lessons.Count == 0 ? 1 : _lessons.Max(l => l.Order) + 1;
            _lessons.Add(CompanyCourseLesson.Create(Id, order, title.Trim(), content.Trim(), fileId));
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal ServiceResult RemoveLesson(Guid lessonId)
        {
            if (Progress != CourseStatus.Draft)
                return ServiceResult.Conflict("Chỉ sửa được bài hướng dẫn khi khóa còn nháp.");
            if (_lessons.RemoveAll(l => l.Id == lessonId) == 0)
                return ServiceResult.NotFound("Không tìm thấy bài hướng dẫn.");
            MarkUpdated();
            return ServiceResult.Success();
        }

        /// <summary>Học viên đánh dấu đã học xong.</summary>
        public ServiceResult CompleteLesson(User trainee, Guid lessonId)
        {
            if (Progress != CourseStatus.Open) return ServiceResult.Conflict("Khóa không mở.");
            var enrollment = trainee is null ? null : FindEnrollment(trainee.Id);
            if (enrollment is null) return ServiceResult.NotFound("Người này chưa ghi danh.");
            if (_lessons.All(l => l.Id != lessonId)) return ServiceResult.NotFound("Không tìm thấy bài hướng dẫn.");

            enrollment.CompleteLesson(lessonId);
            return ServiceResult.Success();
        }

        public int LearningPercent(Guid userId)
        {
            var enrollment = FindEnrollment(userId);
            return enrollment is null || _lessons.Count == 0
                ? 0
                : _lessons.Count(l => enrollment.HasCompleted(l.Id)) * 100 / _lessons.Count;
        }
        #endregion

        #region bài test
        internal ServiceResult<TestPaper> AddTest(Skill skill, string title, int durationMinutes,
            decimal passPercent, bool isFinal)
        {
            if (Progress != CourseStatus.Draft)
                return ServiceResult<TestPaper>.Failure("Chỉ thêm được bài test khi khóa còn nháp.");
            if (isFinal && _tests.Any(t => t.IsFinal))
                return ServiceResult<TestPaper>.Failure("Khóa đã có bài test cuối khóa.");

            var result = NewPaper(skill, title, durationMinutes, passPercent);
            if (!result.IsSuccess) return result;

            _tests.Add(CompanyCourseTest.Create(Id, result.Data!, isFinal));
            MarkUpdated();
            return result;
        }

        /// <summary>Thay đề chưa ai thi, ví dụ đề bị Admin từ chối.</summary>
        internal ServiceResult<TestPaper> ReplaceTest(Guid testPaperId, Skill skill, string title,
            int durationMinutes, decimal passPercent)
        {
            var test = FindTest(testPaperId);
            if (IsFinished || test is null || test.TestPaper.HasAttempts)
                return ServiceResult<TestPaper>.Failure("Không thay được đề này.");

            var result = NewPaper(skill, title, durationMinutes, passPercent);
            if (result.IsSuccess) test.Replace(result.Data!);
            return result;
        }

        private ServiceResult<TestPaper> NewPaper(Skill skill, string title, int durationMinutes, decimal passPercent) =>
            skill is null || skill.Id != SkillId
                ? ServiceResult<TestPaper>.Failure("Kỹ năng không khớp với khóa học.")
                : TestPaper.Create(skill, TrainerUserId, TargetLevel, title, durationMinutes, passPercent);

        internal ServiceResult AddQuestion(Guid testPaperId, string content, QuestionType type, decimal points,
            IReadOnlyCollection<(string Content, bool IsCorrect)>? options) =>
            FindTest(testPaperId)?.TestPaper.AddQuestion(content, type, points, options)
            ?? ServiceResult.NotFound("Không tìm thấy bài test.");

        internal ServiceResult RemoveQuestion(Guid testPaperId, Guid questionId) =>
            FindTest(testPaperId)?.TestPaper.RemoveQuestion(questionId)
            ?? ServiceResult.NotFound("Không tìm thấy bài test.");

        private CompanyCourseTest? FindTest(Guid testPaperId) => _tests.FirstOrDefault(t => t.TestPaperId == testPaperId);
        #endregion

        #region mã nguồn
        internal void SetStorage(ProjectStorageProvider provider, string rootRef)
        {
            StorageProvider = provider;
            StorageRootRef = rootRef;
        }

        internal void AttachProject(Guid userId, Guid companyProjectId) =>
            FindEnrollment(userId)?.AttachProject(companyProjectId);

        /// <summary>Dự án training riêng của học viên.</summary>
        public Guid? ProjectOf(Guid userId) => FindEnrollment(userId)?.CompanyProjectId;
        #endregion

        #region ghi danh, thi và chấm
        internal ServiceResult Enroll(User trainee, DateTime nowUtc)
        {
            if (Progress != CourseStatus.Open || nowUtc > DueAtUtc)
                return ServiceResult.Conflict("Khóa không mở ghi danh.");
            if (trainee is null || trainee.Status != EntityStatus.Active)
                return ServiceResult.Failure("Học viên không hợp lệ.");
            if (trainee.Id == TrainerUserId)
                return ServiceResult.Failure("Người phụ trách không được ghi danh khóa của mình.");
            if (FindEnrollment(trainee.Id) is not null)
                return ServiceResult.Conflict("Đã ghi danh.");

            var current = trainee.Skills.FirstOrDefault(s => s.SkillId == SkillId);
            var eligible = current is null
                ? TargetLevel == SkillLevel.Beginner
                : TargetLevel.GetRank() - current.Level.GetRank() is 0 or 1;
            if (!eligible)
                return ServiceResult.Failure("Cấp hiện tại chưa phù hợp với cấp mục tiêu.");

            _enrollments.Add(CompanyEnrollment.Create(Id, trainee.Id));
            MarkUpdated();
            return ServiceResult.Success("Ghi danh thành công.");
        }

        public ServiceResult<TestAttempt> StartTest(User trainee, Guid testPaperId, DateTime nowUtc,
            IEnumerable<UserBranchSkill>? branches = null)
        {
            if (Progress != CourseStatus.Open || nowUtc > DueAtUtc)
                return ServiceResult<TestAttempt>.Failure("Khóa học không mở để thi.");
            var enrollment = trainee is null ? null : FindEnrollment(trainee.Id);
            if (enrollment is null) return ServiceResult<TestAttempt>.Failure("Người này chưa ghi danh.");
            var test = FindTest(testPaperId);
            if (test is null) return ServiceResult<TestAttempt>.Failure("Không tìm thấy bài test.");

            // Bài cuối khóa chỉ mở khi đã học hết và đạt các bài còn lại
            if (test.IsFinal && (_lessons.Any(l => !enrollment.HasCompleted(l.Id)) ||
                _tests.Any(t => !t.IsFinal && !enrollment.HasPassed(t.TestPaperId))))
                return ServiceResult<TestAttempt>.Failure("Cần học hết bài hướng dẫn và đạt các bài test trước.");

            return enrollment.StartTest(trainee!, test.TestPaper, nowUtc, branches);
        }

        /// <summary>Học viên nộp bài. Không có câu cần chấm tay thì ghi kết quả ngay.</summary>
        public ServiceResult SubmitTest(User trainee, Guid testPaperId)
        {
            var attempt = FindAttempt(trainee, testPaperId);
            if (attempt is null) return ServiceResult.NotFound("Không tìm thấy bài thi.");

            var result = attempt.Submit();
            if (!result.IsSuccess) return result;
            return attempt.Progress == AttemptStatus.Graded ? RecordResult(trainee, testPaperId) : result;
        }

        /// <summary>Tác vụ nền gọi để nộp bài đã quá giờ.</summary>
        public ServiceResult SubmitExpiredTest(User trainee, Guid testPaperId, DateTime nowUtc)
        {
            var attempt = FindAttempt(trainee, testPaperId);
            if (attempt is null || attempt.Progress != AttemptStatus.InProgress || nowUtc <= attempt.DeadlineUtc)
                return ServiceResult.Conflict("Không có bài quá giờ cần nộp.");
            return SubmitTest(trainee, testPaperId);
        }

        internal ServiceResult Grade(User trainee, Guid testPaperId, Guid questionId, decimal score)
        {
            var attempt = FindAttempt(trainee, testPaperId);
            if (attempt is null) return ServiceResult.NotFound("Không tìm thấy bài thi.");

            var result = attempt.Grade(questionId, score);
            if (!result.IsSuccess) return result;
            return attempt.Progress == AttemptStatus.Graded ? RecordResult(trainee, testPaperId) : result;
        }

        /// <summary>Ghi kết quả. Bài cuối khóa mới cập nhật kỹ năng và kết quả ghi danh.</summary>
        public ServiceResult RecordResult(User trainee, Guid testPaperId)
        {
            var attempt = FindAttempt(trainee, testPaperId);
            if (attempt is null || attempt.Progress != AttemptStatus.Graded)
                return ServiceResult.NotFound("Không có bài đã chấm cần ghi kết quả.");

            if (FindTest(testPaperId) is not { IsFinal: true })
            {
                attempt.MarkResultApplied();
                return ServiceResult.Success();
            }

            var result = trainee.ApplyTestResult(attempt);
            if (result.IsSuccess) FindEnrollment(trainee.Id)!.Complete(attempt.IsPassed == true);
            return result;
        }
        #endregion

        private CompanyEnrollment? FindEnrollment(Guid userId) => _enrollments.FirstOrDefault(e => e.UserId == userId);

        private TestAttempt? FindAttempt(User trainee, Guid testPaperId) =>
            trainee is null ? null : FindEnrollment(trainee.Id)?.PendingAttempt(testPaperId);

        private ServiceResult Move(CourseStatus from, CourseStatus to)
        {
            if (Progress != from) return ServiceResult.Conflict("Trạng thái khóa học không phù hợp.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
