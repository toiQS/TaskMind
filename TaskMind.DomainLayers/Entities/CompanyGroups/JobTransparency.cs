using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;
namespace TaskMind.DomainLayers.Entities
{
    internal static class JobRules
    {
        public const int MinDescription = 100;
        public const int MinExplanation = 30;
        public const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        public static bool TooShort(string? text, int min) => (text?.Trim().Length ?? 0) < min;
    }

    #region yêu cầu và tiêu chí
    /// <summary>Yêu cầu kỹ năng cụ thể, gồm cả nhánh công nghệ (vd ASP.NET).</summary>
    public class JobSkillRequirement : EntityBase
    {
        public Guid JobPostingId { get; internal set; }
        public Guid SkillId { get; internal set; }
        public SkillLevel MinLevel { get; internal set; }
        public bool IsMandatory { get; internal set; }
        /// <summary>Kỹ năng này dùng để làm việc gì trong vị trí.</summary>
        public string UsedFor { get; internal set; } = string.Empty;
    }

    /// <summary>Một tiêu chí chấm phỏng vấn, công khai cùng tin tuyển dụng.</summary>
    public class InterviewCriterion : EntityBase
    {
        public Guid JobPostingId { get; internal set; }
        public string Name { get; internal set; } = string.Empty;
        /// <summary>Mô tả thang điểm: mức nào thì được bao nhiêu điểm.</summary>
        public string ScoringGuide { get; internal set; } = string.Empty;
        public int MaxScore { get; internal set; }
        public int PassScore { get; internal set; }
    }

    public class CriterionScore : EntityBase
    {
        public Guid InterviewId { get; internal set; }
        public Guid CriterionId { get; internal set; }
        public int Score { get; internal set; }
        /// <summary>Ứng viên đã trả lời hoặc làm được gì để nhận điểm này.</summary>
        public string Evidence { get; internal set; } = string.Empty;
    }

    public sealed record ScoreInput(Guid CriterionId, int Score, string Evidence);

    public class JobPostingReport : EntityBase
    {
        public Guid JobPostingId { get; internal set; }
        public Guid ReporterUserId { get; internal set; }
        public JobReportReason Reason { get; internal set; }
        public string Detail { get; internal set; } = string.Empty;
        public JobReportStatus Progress { get; internal set; }
        public string? AdminNote { get; internal set; }
    }
    #endregion

    public partial class Interview
    {
        private readonly List<CriterionScore> _scores = new();
        public IReadOnlyCollection<CriterionScore> Scores => _scores.AsReadOnly();

        internal void AddScores(IEnumerable<ScoreInput> inputs) =>
            _scores.AddRange(inputs.Select(s => new CriterionScore
            {
                InterviewId = Id,
                CriterionId = s.CriterionId,
                Score = s.Score,
                Evidence = s.Evidence.Trim()
            }));
    }

    public partial class JobApplication
    {
        /// <summary>Yêu cầu kỹ năng hoặc tiêu chí mà ứng viên chưa đạt.</summary>
        public Guid? FailedItemId { get; internal set; }
    }

    public partial class JobPosting
    {
        private readonly List<JobSkillRequirement> _skillRequirements = new();
        public IReadOnlyCollection<JobSkillRequirement> SkillRequirements => _skillRequirements.AsReadOnly();

        private readonly List<InterviewCriterion> _criteria = new();
        public IReadOnlyCollection<InterviewCriterion> Criteria => _criteria.AsReadOnly();

        private readonly List<JobPostingReport> _reports = new();
        public IReadOnlyCollection<JobPostingReport> Reports => _reports.AsReadOnly();

        /// <summary>Công khai trên tin để ứng viên tham khảo.</summary>
        public int UpheldReportCount => _reports.Count(r => r.Progress == JobReportStatus.Upheld);

        #region công ty soạn tin (gọi qua Recruitment, chỉ khi còn nháp)
        internal ServiceResult AddSkillRequirement(Skill skill, SkillLevel minLevel, bool mandatory, string usedFor)
        {
            if (Progress != JobPostingStatus.Draft) return ServiceResult.Conflict("Chỉ sửa được khi tin còn nháp.");
            if (skill is null || !skill.IsApproved || skill.Status != EntityStatus.Active || !Enum.IsDefined(minLevel))
                return ServiceResult.Failure("Kỹ năng hoặc cấp độ không hợp lệ.");
            if (JobRules.TooShort(usedFor, JobRules.MinExplanation))
                return ServiceResult.Failure("Cần mô tả kỹ năng dùng cho công việc gì (ít nhất 30 ký tự).");
            if (_skillRequirements.Any(r => r.SkillId == skill.Id))
                return ServiceResult.Conflict("Kỹ năng đã có trong yêu cầu.");
            _skillRequirements.Add(new JobSkillRequirement
            {
                JobPostingId = Id,
                SkillId = skill.Id,
                MinLevel = minLevel,
                IsMandatory = mandatory,
                UsedFor = usedFor.Trim()
            });
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal ServiceResult AddCriterion(string name, string scoringGuide, int maxScore, int passScore)
        {
            if (Progress != JobPostingStatus.Draft) return ServiceResult.Conflict("Chỉ sửa được khi tin còn nháp.");
            if (string.IsNullOrWhiteSpace(name) || JobRules.TooShort(scoringGuide, JobRules.MinExplanation) ||
                maxScore is < 1 or > 100 || passScore < 1 || passScore > maxScore)
                return ServiceResult.Failure("Tiêu chí cần tên, mô tả thang điểm và điểm đạt hợp lệ.");
            _criteria.Add(new InterviewCriterion
            {
                JobPostingId = Id,
                Name = name.Trim(),
                ScoringGuide = scoringGuide.Trim(),
                MaxScore = maxScore,
                PassScore = passScore
            });
            MarkUpdated();
            return ServiceResult.Success();
        }

        private ServiceResult CheckTransparency() =>
            JobRules.TooShort(Description, JobRules.MinDescription) ||
            !_skillRequirements.Any(r => r.IsMandatory) || _criteria.Count == 0
                ? ServiceResult.Failure("Cần mô tả công việc (từ 100 ký tự), ít nhất một kỹ năng bắt buộc " +
                    "và một tiêu chí chấm phỏng vấn.")
                : ServiceResult.Success();
        #endregion

        #region chấm và loại
        internal ServiceResult ScoreInterview(Guid applicationId, Guid interviewId,
            IReadOnlyCollection<ScoreInput> scores, string? note, DateTime nowUtc) =>
            OnApplication(applicationId, application =>
            {
                var interview = application.FindInterview(interviewId);
                if (interview is null) return InterviewNotFound();
                if (scores is null || scores.Any(s => s is null) || scores.Count != _criteria.Count ||
                    _criteria.Any(c => scores.Count(s => s.CriterionId == c.Id) != 1))
                    return ServiceResult.Failure("Phải chấm đúng một lần cho mỗi tiêu chí đã công bố.");
                if (scores.Any(s => s.Score < 0 ||
                        s.Score > _criteria.First(c => c.Id == s.CriterionId).MaxScore ||
                        JobRules.TooShort(s.Evidence, JobRules.MinExplanation)))
                    return ServiceResult.Failure("Điểm ngoài thang hoặc nhận xét quá ngắn (ít nhất 30 ký tự).");

                var passed = scores.All(s => s.Score >= _criteria.First(c => c.Id == s.CriterionId).PassScore);
                var result = interview.Complete(passed, note, nowUtc);
                if (result.IsSuccess) interview.AddScores(scores);
                return result;
            });

        internal ServiceResult RejectWithReason(Guid applicationId, Guid failedItemId, string explanation) =>
            OnApplication(applicationId, application =>
            {
                if (!_skillRequirements.Any(r => r.Id == failedItemId) && !_criteria.Any(c => c.Id == failedItemId))
                    return ServiceResult.Failure("Phải chỉ ra yêu cầu hoặc tiêu chí đã công bố mà ứng viên chưa đạt.");
                if (JobRules.TooShort(explanation, JobRules.MinExplanation))
                    return ServiceResult.Failure("Giải thích cụ thể ít nhất 30 ký tự.");
                var result = application.Reject(explanation);
                if (result.IsSuccess) application.FailedItemId = failedItemId;
                return result;
            });
        #endregion

        #region báo cáo
        /// <summary>Cần load Reports trước khi gọi.</summary>
        public ServiceResult Report(User reporter, JobReportReason reason, string detail)
        {
            if (reporter is not { Status: EntityStatus.Active }) return ServiceResult.Forbidden(JobRules.Denied);
            if (Progress == JobPostingStatus.Draft || !Enum.IsDefined(reason) ||
                JobRules.TooShort(detail, JobRules.MinExplanation))
                return ServiceResult.Failure("Cần chọn lý do và mô tả cụ thể (ít nhất 30 ký tự).");
            if (_reports.Any(r => r.ReporterUserId == reporter.Id && r.Progress == JobReportStatus.Pending))
                return ServiceResult.Conflict("Bạn đã có báo cáo đang chờ xử lý.");
            _reports.Add(new JobPostingReport
            {
                JobPostingId = Id,
                ReporterUserId = reporter.Id,
                Reason = reason,
                Detail = detail.Trim()
            });
            MarkUpdated();
            return ServiceResult.Success();
        }

        /// <param name="takeDown">Gỡ tin nếu báo cáo đúng.</param>
        public ServiceResult ResolveReport(Admin admin, Guid reportId, bool upheld, string note, bool takeDown)
        {
            if (admin is not { Status: EntityStatus.Active }) return ServiceResult.Forbidden(JobRules.Denied);
            var report = _reports.FirstOrDefault(r => r.Id == reportId);
            if (report is null) return ServiceResult.NotFound("Không tìm thấy báo cáo.");
            if (report.Progress != JobReportStatus.Pending) return ServiceResult.Conflict("Báo cáo đã được xử lý.");
            if (string.IsNullOrWhiteSpace(note)) return ServiceResult.Failure("Phải ghi kết luận.");
            report.Progress = upheld ? JobReportStatus.Upheld : JobReportStatus.Dismissed;
            report.AdminNote = note.Trim();
            if (upheld && takeDown)
            {
                Progress = JobPostingStatus.Cancelled;
                CancelOpenInterviews();
            }
            MarkUpdated();
            return ServiceResult.Success();
        }
        #endregion
    }

    public static partial class Recruitment
    {
        public static ServiceResult AddSkillRequirement(Company company, JobPosting posting, Guid actorUserId,
            Skill skill, SkillLevel minLevel, bool mandatory, string usedFor) =>
            IfRecruiter(company, posting, actorUserId,
                () => posting.AddSkillRequirement(skill, minLevel, mandatory, usedFor));

        public static ServiceResult AddCriterion(Company company, JobPosting posting, Guid actorUserId,
            string name, string scoringGuide, int maxScore, int passScore) =>
            IfRecruiter(company, posting, actorUserId,
                () => posting.AddCriterion(name, scoringGuide, maxScore, passScore));

        public static ServiceResult RecordInterviewResult(Company company, JobPosting posting, Guid actorUserId,
            Guid applicationId, Guid interviewId, IReadOnlyCollection<ScoreInput> scores, string? note,
            DateTime nowUtc) =>
            IfRecruiter(company, posting, actorUserId,
                () => posting.ScoreInterview(applicationId, interviewId, scores, note, nowUtc));

        public static ServiceResult Reject(Company company, JobPosting posting, Guid actorUserId,
            Guid applicationId, Guid failedItemId, string explanation) =>
            IfRecruiter(company, posting, actorUserId,
                () => posting.RejectWithReason(applicationId, failedItemId, explanation));
    }
}
