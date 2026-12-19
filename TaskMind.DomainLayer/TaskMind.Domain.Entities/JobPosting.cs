using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities
{
    public sealed record JobPostingDetails(
        string Title,
        string Description,
        string Location,
        string EmploymentType,
        string Position,
        string WorkingTime,
        decimal? SalaryMin,
        decimal? SalaryMax,
        string Benefits,
        string Requirements);

    /// <summary>Aggregate Root JobPosting [MỚI] — tin tuyển dụng do Company đăng (mục 4.18).</summary>
    [Index(nameof(CompanyId), nameof(PostingStatus))]
    public class JobPosting : AggregateRoot
    {
        public Guid CompanyId { get; private set; }
        [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(CompanyId))]
        public Company Company { get; private set; } = null!;
        public string Title { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public string Location { get; private set; } = string.Empty;
        public string EmploymentType { get; private set; } = string.Empty;
        public string Position { get; private set; } = string.Empty;
        public string WorkingTime { get; private set; } = string.Empty;
        public decimal? SalaryMin { get; private set; }
        public decimal? SalaryMax { get; private set; }
        public string Benefits { get; private set; } = string.Empty;
        public string Requirements { get; private set; } = string.Empty;

        private readonly List<JobPostingSkill> _requiredSkills = new();
        public IReadOnlyCollection<JobPostingSkill> RequiredSkills => _requiredSkills.AsReadOnly();
        [NotMapped]
        public IReadOnlyCollection<Guid> RequiredSkillIds => _requiredSkills.Select(skill => skill.SkillId).ToArray();

        /// <summary>Đặt tên khác "Status" để không che khuất EntityBase.Status (EntityStatus).</summary>
        public JobPostingStatus PostingStatus { get; private set; } = JobPostingStatus.Draft;

        private JobPosting() { }

        private JobPosting(Guid companyId, string title)
        {
            CompanyId = companyId;
            Title = title;
        }

        public static Result<JobPosting> Create(Guid companyId, string title, IEnumerable<Guid>? requiredSkillIds = null)
        {
            if (companyId == Guid.Empty)
                return Result<JobPosting>.Failure("CompanyId không hợp lệ.");
            if (string.IsNullOrWhiteSpace(title))
                return Result<JobPosting>.Failure("Tiêu đề tin tuyển dụng không được để trống.");

            var posting = new JobPosting(companyId, title.Trim());
            if (requiredSkillIds != null)
            {
                var skillIds = requiredSkillIds.Distinct().ToArray();
                if (skillIds.Contains(Guid.Empty))
                    return Result<JobPosting>.Failure("SkillId không hợp lệ.");
                posting._requiredSkills.AddRange(skillIds.Select(JobPostingSkill.Create));
            }

            return Result<JobPosting>.Success(posting);
        }

        public static Result<JobPosting> Create(
            Guid companyId,
            JobPostingDetails details,
            IEnumerable<Guid>? requiredSkillIds = null)
        {
            if (companyId == Guid.Empty)
                return Result<JobPosting>.Failure("CompanyId không hợp lệ.");

            var validationError = ValidateDetails(details);
            if (validationError is not null)
                return Result<JobPosting>.Failure(validationError);

            var skillIds = requiredSkillIds?.Distinct().ToArray() ?? Array.Empty<Guid>();
            if (skillIds.Contains(Guid.Empty))
                return Result<JobPosting>.Failure("SkillId không hợp lệ.");

            var posting = new JobPosting(companyId, details.Title.Trim());
            posting.ApplyDetails(details);
            posting._requiredSkills.AddRange(skillIds.Select(JobPostingSkill.Create));
            return Result<JobPosting>.Success(posting);
        }

        public Result AddRequiredSkill(Guid skillId)
        {
            if (skillId == Guid.Empty) return Result.Failure("SkillId không hợp lệ.");
            if (!_requiredSkills.Any(skill => skill.SkillId == skillId))
                _requiredSkills.Add(JobPostingSkill.Create(skillId));
            return Result.Success();
        }

        public Result UpdateDraft(JobPostingDetails details, IEnumerable<Guid>? requiredSkillIds = null)
        {
            if (PostingStatus != JobPostingStatus.Draft)
                return Result.Failure("Chỉ có thể cập nhật tin tuyển dụng ở trạng thái nháp.");

            var validationError = ValidateDetails(details);
            if (validationError is not null)
                return Result.Failure(validationError);

            var skillIds = requiredSkillIds?.Distinct().ToArray() ?? Array.Empty<Guid>();
            if (skillIds.Contains(Guid.Empty))
                return Result.Failure("SkillId không hợp lệ.");

            Title = details.Title.Trim();
            ApplyDetails(details);
            _requiredSkills.Clear();
            _requiredSkills.AddRange(skillIds.Select(JobPostingSkill.Create));
            return Result.Success();
        }

        public Result UpdateDraft(string title, IEnumerable<Guid>? requiredSkillIds)
        {
            if (PostingStatus != JobPostingStatus.Draft)
                return Result.Failure("Chỉ có thể cập nhật tin tuyển dụng ở trạng thái nháp.");
            if (string.IsNullOrWhiteSpace(title))
                return Result.Failure("Tiêu đề tin tuyển dụng không được để trống.");

            var skillIds = requiredSkillIds?.Distinct().ToArray() ?? Array.Empty<Guid>();
            if (skillIds.Contains(Guid.Empty))
                return Result.Failure("SkillId không hợp lệ.");

            Title = title.Trim();
            _requiredSkills.Clear();
            _requiredSkills.AddRange(skillIds.Select(JobPostingSkill.Create));
            return Result.Success();
        }

        public Result Open()
        {
            if (PostingStatus != JobPostingStatus.Draft)
                return Result.Failure("Chỉ tin tuyển dụng ở trạng thái nháp mới có thể mở.");
            PostingStatus = JobPostingStatus.Open;
            return Result.Success();
        }

        public Result Close()
        {
            if (PostingStatus != JobPostingStatus.Open)
                return Result.Failure("Chỉ có thể đóng tin đang mở.");
            PostingStatus = JobPostingStatus.Closed;
            return Result.Success();
        }

        public Result Cancel()
        {
            if (PostingStatus == JobPostingStatus.Closed)
                return Result.Failure("Tin đã đóng, không thể huỷ.");
            if (PostingStatus == JobPostingStatus.Cancelled)
                return Result.Failure("Tin tuyển dụng đã bị huỷ trước đó.");
            PostingStatus = JobPostingStatus.Cancelled;
            return Result.Success();
        }

        private void ApplyDetails(JobPostingDetails details)
        {
            Description = details.Description.Trim();
            Location = details.Location?.Trim() ?? string.Empty;
            EmploymentType = details.EmploymentType.Trim();
            Position = details.Position.Trim();
            WorkingTime = details.WorkingTime.Trim();
            SalaryMin = details.SalaryMin;
            SalaryMax = details.SalaryMax;
            Benefits = details.Benefits.Trim();
            Requirements = details.Requirements.Trim();
        }

        private static string? ValidateDetails(JobPostingDetails details)
        {
            if (details is null)
                return "Thông tin tin tuyển dụng không hợp lệ.";
            if (string.IsNullOrWhiteSpace(details.Title) ||
                string.IsNullOrWhiteSpace(details.Description) ||
                string.IsNullOrWhiteSpace(details.EmploymentType) ||
                string.IsNullOrWhiteSpace(details.Position) ||
                string.IsNullOrWhiteSpace(details.WorkingTime) ||
                string.IsNullOrWhiteSpace(details.Benefits) ||
                string.IsNullOrWhiteSpace(details.Requirements))
                return "Tiêu đề, mô tả, vị trí, hình thức, thời gian làm việc, phúc lợi và yêu cầu là bắt buộc.";
            if (details.SalaryMin is decimal minimum && !IsValidSalary(minimum))
                return "Mức lương tối thiểu phải là số nguyên dương.";
            if (details.SalaryMax is decimal maximum && !IsValidSalary(maximum))
                return "Mức lương tối đa phải là số nguyên dương.";
            if (details.SalaryMax.HasValue &&
                (!details.SalaryMin.HasValue || details.SalaryMax <= details.SalaryMin))
                return "Mức lương tối đa phải lớn hơn mức lương tối thiểu.";

            return null;
        }

        private static bool IsValidSalary(decimal amount) =>
            amount > 0 && amount == decimal.Truncate(amount);

        [Microsoft.EntityFrameworkCore.PrimaryKey(nameof(JobPostingId), nameof(SkillId))]
        public sealed class JobPostingSkill
        {
            public Guid JobPostingId { get; private set; }
            public Guid SkillId { get; private set; }
            [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(SkillId))]
            public Skill Skill { get; private set; } = null!;

            private JobPostingSkill() { }

            private JobPostingSkill(Guid skillId) => SkillId = skillId;

            internal static JobPostingSkill Create(Guid skillId) => new(skillId);
        }
    }
}
