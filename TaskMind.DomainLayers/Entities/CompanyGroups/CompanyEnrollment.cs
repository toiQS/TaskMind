using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

    /// <summary>Ghi danh của một người dùng vào khóa đào tạo.</summary>
    public class CompanyEnrollment : EntityBase
    {
        public Guid CourseId { get; private set; }
        public Guid UserId { get; private set; }
        public EnrollmentStatus Progress { get; private set; }
        public Guid? CompanyProjectId { get; private set; }

        private readonly List<CompanyLessonCompletion> _completedLessons = new();
        public IReadOnlyCollection<CompanyLessonCompletion> CompletedLessons => _completedLessons.AsReadOnly();

        private readonly List<TestAttempt> _attempts = new();
        public IReadOnlyCollection<TestAttempt> Attempts => _attempts.AsReadOnly();

        private CompanyEnrollment() { }

        internal static CompanyEnrollment Create(Guid courseId, Guid userId) =>
            new() { CourseId = courseId, UserId = userId };

        /// <summary>Lượt thi đang làm, chờ chấm hoặc chưa ghi kết quả.</summary>
        internal TestAttempt? PendingAttempt(Guid testPaperId) =>
            _attempts.FirstOrDefault(a => a.TestPaperId == testPaperId && !a.IsResultApplied);

        internal bool HasPendingAttempt => _attempts.Any(a => !a.IsResultApplied);

        public bool HasPassed(Guid testPaperId) =>
            _attempts.Any(a => a.TestPaperId == testPaperId && a.IsResultApplied && a.IsPassed == true);

        public bool HasCompleted(Guid lessonId) => _completedLessons.Any(c => c.LessonId == lessonId);

        internal void AttachProject(Guid companyProjectId)
        {
            CompanyProjectId = companyProjectId;
            MarkUpdated();
        }

        internal void CompleteLesson(Guid lessonId)
        {
            if (HasCompleted(lessonId)) return;
            _completedLessons.Add(CompanyLessonCompletion.Create(Id, lessonId));
            if (Progress == EnrollmentStatus.Enrolled) Progress = EnrollmentStatus.Learning;
            MarkUpdated();
        }

        internal ServiceResult<TestAttempt> StartTest(User trainee, TestPaper testPaper, DateTime nowUtc,
            IEnumerable<UserBranchSkill>? branches = null)
        {
            if (HasPassed(testPaper.Id))
                return ServiceResult<TestAttempt>.Failure("Bạn đã đạt bài test này.");
            if (PendingAttempt(testPaper.Id) is not null)
                return ServiceResult<TestAttempt>.Failure("Lượt thi trước chưa có kết quả.");

            var result = TestAttempt.Start(trainee, testPaper, nowUtc, branches);
            if (!result.IsSuccess) return result;

            _attempts.Add(result.Data!);
            if (Progress == EnrollmentStatus.Enrolled) Progress = EnrollmentStatus.Learning;
            MarkUpdated();
            return result;
        }

        internal void Complete(bool passed)
        {
            Progress = passed ? EnrollmentStatus.Passed : EnrollmentStatus.Failed;
            MarkUpdated();
        }
    }
