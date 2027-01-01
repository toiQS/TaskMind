using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

    public class CompanyProject : EntityBase
    {
        public Guid ProjectId { get; private set; }
        public Guid CompanyId { get; private set; }

        [ForeignKey(nameof(CompanyId))]
        public Company Company { get; private set; } = null!;
        [ForeignKey(nameof(ProjectId))]
        public Project Project { get; private set; } = null!;

        private readonly List<CompanyProjectMember> _members = new();
        public IReadOnlyCollection<CompanyProjectMember> Members => _members.AsReadOnly();

        private CompanyProject() { }

        /// <summary>
        /// Chủ sở hữu sản phẩm khi CompanyId chỉ là bên phát triển thuê; null là cùng một công ty.
        /// </summary>
        public Guid? ProductOwnerCompanyId { get; private set; }
        [NotMapped]
        public bool IsOutsourced => ProductOwnerCompanyId is not null;

        private readonly List<MilestoneAcceptance> _acceptances = new();
        public IReadOnlyCollection<MilestoneAcceptance> Acceptances => _acceptances.AsReadOnly();

        public bool IsAccepted(Guid milestoneId) =>
            _acceptances.Any(a => a.MilestoneId == milestoneId && a.Accepted);

        /// <summary>Giữ toàn bộ lịch sử nghiệm thu, kể cả các lần từ chối.</summary>
        internal void RecordAcceptance(Guid milestoneId, bool accepted, string note, Guid userId)
        {
            _acceptances.Add(MilestoneAcceptance.Create(Id, milestoneId, accepted, note, userId));
            MarkUpdated();
        }

        /// <summary>Đổi công ty vận hành: nhân sự cũ rời dự án, thiết bị cũ bị thu hồi.</summary>
        internal ServiceResult TransferTo(Guid companyId, Guid newOwnerMemberId, Guid? productOwnerCompanyId)
        {
            foreach (var member in _members.Where(m => m.IsActive)) member.Leave();
            foreach (var workspace in Repository?.Workspaces ?? Array.Empty<LocalProjectWorkspace>())
                workspace.Revoke();
            CompanyId = companyId;
            ProductOwnerCompanyId = productOwnerCompanyId;
            var added = AddMember(newOwnerMemberId, ProjectRole.Owner, asCreator: true);
            return added.IsSuccess ? ServiceResult.Success() : ServiceResult.Failure(added.Message);
        }

        public bool IsTraining { get; private set; }
        internal void MarkTraining() { IsTraining = true; MarkUpdated(); }

        private CompanyProject(Guid companyId, Project project)
        {
            CompanyId = companyId;
            ProjectId = project.Id;
            Project = project;
        }

        /// <param name="creatorMemberId">Id của CompanyMember tạo dự án.</param>
        internal static ServiceResult<CompanyProject> Create(Guid companyId, string title, string description, Guid creatorMemberId)
        {
            if (companyId == Guid.Empty || creatorMemberId == Guid.Empty)
                return ServiceResult<CompanyProject>.Failure("Công ty hoặc người tạo không hợp lệ.");
            var project = Project.Create(title, description);
            if (!project.IsSuccess || project.Data is null) return ServiceResult<CompanyProject>.Failure(project.Message);
            var companyProject = new CompanyProject(companyId, project.Data);
            var added = companyProject.AddMember(creatorMemberId, ProjectRole.Owner, asCreator: true);
            return added;
        }

        public ProjectRepository? Repository { get; private set; }

        internal ServiceResult CreateRepository(ProjectStorageProvider provider, string rootRef)
        {
            if (Repository is not null) return ServiceResult.Conflict("Dự án đã có kho.");
            var created = ProjectRepository.Create(Id, provider, rootRef);
            if (!created.IsSuccess) return ServiceResult.Failure(created.Message);
            Repository = created.Data;
            MarkUpdated();
            return ServiceResult.Success();
        }

        #region interacts with members of project

        internal ServiceResult<CompanyProject> AddMember(Guid companyMemberId, ProjectRole role) =>
            AddMember(companyMemberId, role, asCreator: false);

        private ServiceResult<CompanyProject> AddMember(Guid companyMemberId, ProjectRole role, bool asCreator)
        {
            if (!Enum.IsDefined(role) || (role == ProjectRole.Owner && !asCreator))
                return ServiceResult<CompanyProject>.Failure("Vai trò không hợp lệ. Đổi Owner bằng ChangeOwner.");
            if (_members.Any(x => x.IsActive && x.CompanyMemberId == companyMemberId))
                return ServiceResult<CompanyProject>.Failure("Thành viên đã có trong dự án.");
            var member = CompanyProjectMember.Add(Id, companyMemberId, role);
            if (!member.IsSuccess || member.Data is null) return ServiceResult<CompanyProject>.Failure(member.Message);
            _members.Add(member.Data); MarkUpdated();
            return ServiceResult<CompanyProject>.Success(this);
        }

        internal ServiceResult<CompanyProject> RemoveMember(Guid memberId)
        {
            var member = _members.FirstOrDefault(x => x.Id == memberId);
            if (member is null) return ServiceResult<CompanyProject>.NotFound();
            if (member.Role == ProjectRole.Owner)
                return ServiceResult<CompanyProject>.Failure("Không thể xoá Owner.");
            var result = member.Leave();
            return result.IsSuccess
                ? ServiceResult<CompanyProject>.Success(this)
                : ServiceResult<CompanyProject>.Failure(result.Message);
        }

        internal ServiceResult<CompanyProject> ChangeRole(Guid memberId, ProjectRole role)
        {
            var member = _members.FirstOrDefault(x => x.Id == memberId && x.IsActive);
            if (member is null) return ServiceResult<CompanyProject>.NotFound();
            if (!Enum.IsDefined(role) || role is ProjectRole.None or ProjectRole.Owner || member.Role == ProjectRole.Owner)
                return ServiceResult<CompanyProject>.Failure("Không thể đổi sang vai trò này.");
            var result = member.ChangeRole(role);
            return result.IsSuccess
                ? ServiceResult<CompanyProject>.Success(this)
                : ServiceResult<CompanyProject>.Failure(result.Message);
        }

        internal ServiceResult<CompanyProject> ChangeOwner(Guid newOwnerId)
        {
            var next = _members.FirstOrDefault(x => x.Id == newOwnerId && x.IsActive);
            var current = _members.FirstOrDefault(x => x.Role == ProjectRole.Owner && x.IsActive);
            if (next is null || current is null) return ServiceResult<CompanyProject>.NotFound();
            if (next == current) return ServiceResult<CompanyProject>.Failure("Người này đang là Owner.");
            current.ChangeRole(ProjectRole.TechnicalLeader);
            next.ChangeRole(ProjectRole.Owner);
            return ServiceResult<CompanyProject>.Success(this);
        }
        #endregion
    }
