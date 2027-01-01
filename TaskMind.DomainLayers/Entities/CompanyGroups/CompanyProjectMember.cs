using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

    public class CompanyProjectMember : EntityBase
    {
        public Guid CompanyProjectId { get; private set; }
        public Guid CompanyMemberId { get; private set; }
        public ProjectRole Role { get; private set; }
        public DateTime JoinedAt { get; private set; }
        public DateTime? LeftAt { get; private set; }
        public bool IsActive => LeftAt == null;

        [ForeignKey(nameof(CompanyProjectId))]
        public CompanyProject CompanyProject { get; private set; } = null!;
        [ForeignKey(nameof(CompanyMemberId))]
        public CompanyMember CompanyMember { get; private set; } = null!;

        private CompanyProjectMember() { }

        private CompanyProjectMember(Guid projectId, Guid companyMemberId, ProjectRole role)
        {
            CompanyProjectId = projectId;
            CompanyMemberId = companyMemberId;
            Role = role;
        }

        internal static ServiceResult<CompanyProjectMember> Add(Guid projectId, Guid memberId, ProjectRole role)
        {
            if (projectId.Equals(Guid.Empty)) return ServiceResult<CompanyProjectMember>.Failure();
            if (memberId.Equals(Guid.Empty)) return ServiceResult<CompanyProjectMember>.Failure();
            if (role.Equals(ProjectRole.None)) return ServiceResult<CompanyProjectMember>.Failure("");
            return ServiceResult<CompanyProjectMember>.Success(new CompanyProjectMember(projectId, memberId, role));
        }

        internal ServiceResult<CompanyProjectMember> ChangeRole(ProjectRole newRole)
        {
            if (!IsActive) return ServiceResult<CompanyProjectMember>.Failure("Không thể đổi vai trò của thành viên đã rời dự án.");
            Role = newRole; MarkUpdated();
            return ServiceResult<CompanyProjectMember>.Success(this);
        }

        internal ServiceResult<CompanyProjectMember> Leave()
        {
            if (!IsActive) return ServiceResult<CompanyProjectMember>.Failure("Thành viên đã rời dự án trước đó.");
            LeftAt = DateTime.UtcNow; MarkUpdated();
            return ServiceResult<CompanyProjectMember>.Success(this);
        }
    }
