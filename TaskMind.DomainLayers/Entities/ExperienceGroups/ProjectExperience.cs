using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ExperienceGroups;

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
