using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities
{
    #region work experience
    /// <summary>Kinh nghiệm làm việc, chỉ sinh từ hợp đồng lao động (người dùng không tự nhập).</summary>
    public class WorkExperience : EntityBase
    {
        public Guid UserId { get; private set; }
        public Guid ContractId { get; private set; }
        public Guid CompanyId { get; private set; }
        public string CompanyName { get; private set; } = string.Empty;
        public string Position { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public DateTime StartDateUtc { get; private set; }
        public DateTime? EndDateUtc { get; private set; }

        private WorkExperience() { }

        /// <summary>Gọi khi hợp đồng có hiệu lực.</summary>
        public static ServiceResult<WorkExperience> FromContract(LaborContract contract, Company company,
            DateTime nowUtc)
        {
            if (contract is null || company is null || contract.CompanyId != company.Id ||
                contract.Progress is not (ContractStatus.Active or ContractStatus.Expired or ContractStatus.Terminated))
                return ServiceResult<WorkExperience>.Failure("Hợp đồng chưa đủ điều kiện ghi kinh nghiệm.");

            return ServiceResult<WorkExperience>.Success(new WorkExperience
            {
                UserId = contract.UserId,
                ContractId = contract.Id,
                CompanyId = company.Id,
                CompanyName = company.CompanyName,
                Position = contract.Position,
                Description = contract.JobDescription,
                StartDateUtc = contract.EffectiveDateUtc,
                EndDateUtc = contract.EndedAt(nowUtc)
            });
        }

        /// <summary>Gọi khi hợp đồng bị chấm dứt hoặc hết hạn.</summary>
        public ServiceResult Sync(LaborContract contract, DateTime nowUtc)
        {
            if (contract is null || contract.Id != ContractId)
                return ServiceResult.Failure("Hợp đồng không khớp.");
            EndDateUtc = contract.EndedAt(nowUtc);
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
    #endregion

    #region project experience
    /// <summary>Số liệu đóng góp do tầng ứng dụng tổng hợp từ yêu cầu và commit.</summary>
    public sealed record ContributionData(string ProjectTitle, int CompletedRequirements,
        int CompletedWeight, int CommitCount);

    /// <summary>Kinh nghiệm dự án của một lượt tham gia.</summary>
    public class ProjectExperience : EntityBase
    {
        public Guid UserId { get; private set; }
        public Guid ProjectMemberId { get; private set; }
        public Guid CompanyId { get; private set; }
        public string ProjectTitle { get; private set; } = string.Empty;
        public ProjectRole Role { get; private set; }
        public DateTime JoinedAtUtc { get; private set; }
        public DateTime? LeftAtUtc { get; private set; }
        public bool IsTraining { get; private set; }
        public int CompletedRequirements { get; private set; }
        public int CompletedWeight { get; private set; }
        public int CommitCount { get; private set; }

        private ProjectExperience() { }

        public static ServiceResult<ProjectExperience> FromMembership(Company company, CompanyProject project,
            CompanyProjectMember member, ContributionData data)
        {
            var companyMember = company?.Members.FirstOrDefault(m => m.Id == member?.CompanyMemberId);
            if (companyMember is null || project is null || member is null ||
                project.CompanyId != company!.Id || member.CompanyProjectId != project.Id)
                return ServiceResult<ProjectExperience>.Failure("Dữ liệu tham gia dự án không khớp.");

            var experience = new ProjectExperience
            {
                UserId = companyMember.UserId,
                ProjectMemberId = member.Id,
                CompanyId = company.Id,
                IsTraining = project.IsTraining,
                JoinedAtUtc = member.JoinedAt
            };
            var result = experience.Sync(member, data);
            return result.IsSuccess
                ? ServiceResult<ProjectExperience>.Success(experience)
                : ServiceResult<ProjectExperience>.Failure(result.Message);
        }

        public ServiceResult Sync(CompanyProjectMember member, ContributionData data)
        {
            if (member is null || member.Id != ProjectMemberId || data is null ||
                string.IsNullOrWhiteSpace(data.ProjectTitle) ||
                data.CompletedRequirements < 0 || data.CompletedWeight < 0 || data.CommitCount < 0)
                return ServiceResult.Failure("Số liệu đóng góp không hợp lệ.");

            ProjectTitle = data.ProjectTitle.Trim();
            Role = member.Role;
            LeftAtUtc = member.LeftAt;
            CompletedRequirements = data.CompletedRequirements;
            CompletedWeight = data.CompletedWeight;
            CommitCount = data.CommitCount;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
    #endregion

    public static class ExperienceCalculator
    {
        /// <summary>Tổng thời gian làm việc, các hợp đồng chồng lấn chỉ tính một lần.</summary>
        public static TimeSpan TotalWorkTime(IEnumerable<WorkExperience> items, DateTime nowUtc)
        {
            var total = TimeSpan.Zero;
            var coveredUntil = DateTime.MinValue;
            foreach (var item in items.OrderBy(i => i.StartDateUtc))
            {
                var end = item.EndDateUtc is { } e && e < nowUtc ? e : nowUtc;
                var start = item.StartDateUtc > coveredUntil ? item.StartDateUtc : coveredUntil;
                if (end <= start) continue;
                total += end - start;
                coveredUntil = end;
            }
            return total;
        }
    }
}