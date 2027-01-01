using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities;

public partial class Company : EntityBase
{
        #region dự án
        public ServiceResult<CompanyProject> CreateProject(Guid adminUserId, Guid ownerUserId, string title, string description)
        {
            if (!CanManageProjects(adminUserId))
                return ServiceResult<CompanyProject>.Forbidden(Denied);
            var owner = FindMember(ownerUserId);
            if (owner is null) return ServiceResult<CompanyProject>.NotFound("Owner phải là thành viên công ty.");
            var eligibility = ValidateProjectOwner(owner);
            if (!eligibility.IsSuccess) return ServiceResult<CompanyProject>.Failure(eligibility.Message);
            var created = CompanyProject.Create(Id, title, description, owner.Id);
            if (created.IsSuccess && created.Data is not null)
            {
                _projects.Add(created.Data);
                MarkUpdated();
                SyncChats();
            }
            return created;
        }

        public ServiceResult UpdateProject(Guid userId, Guid companyProjectId, string title, string description)
        {
            var (p, _) = Authorize(companyProjectId, userId, ProjectRole.Owner, ProjectRole.ProjectManager);
            return p is null ? ServiceResult.Forbidden(Denied) : From(p.Project.UpdateDetails(title, description));
        }

        public ServiceResult ChangeProjectStatus(Guid userId, Guid companyProjectId, ProjectStatus status)
        {
            var (p, _) = Authorize(companyProjectId, userId, ProjectRole.Owner, ProjectRole.ProjectManager);
            if (p is null) return ServiceResult.Forbidden(Denied);
            if (status == ProjectStatus.Completed && p.IsOutsourced &&
                p.Project.Milestones.Any(m => !p.IsAccepted(m.Id)))
                return ServiceResult.Conflict("Chủ sản phẩm chưa nghiệm thu hết các mốc.");
            return From(p.Project.ChangeStatus(status));
        }
        #endregion

        #region nhân sự mượn
        /// <summary>Thêm người được cho mượn vào đúng một dự án. Gọi qua Secondment.</summary>
        internal ServiceResult AddSecondee(Guid userId, Guid companyProjectId, ProjectRole role)
        {
            var project = FindProject(companyProjectId);
            if (!IsOperational || project is null || project.IsTraining || role == ProjectRole.Owner)
                return ServiceResult.Failure("Dự án hoặc vai trò không hợp lệ.");
            var member = _members.FirstOrDefault(m => m.UserId == userId);
            if (member?.Status == EntityStatus.Active)
                return ServiceResult.Conflict("Người này đang thuộc công ty.");
            var isNew = member is null;
            if (member is null)
            {
                var created = CompanyMember.AddMember(userId, Id, CompanyType.Seconded);
                if (created.Data is null) return ServiceResult.Failure("Thông tin thành viên không hợp lệ.");
                member = created.Data;
            }
            var added = project.AddMember(member.Id, role);
            if (!added.IsSuccess) return ServiceResult.Failure(added.Message);
            if (isNew) _members.Add(member);
            else
            {
                member.ChangeType(CompanyType.Seconded);
                member.UpdateStatus(EntityStatus.Active);
            }
            MarkUpdated();
            SyncChats();
            return ServiceResult.Success();
        }

        internal void RemoveSecondee(Guid userId)
        {
            var member = _members.FirstOrDefault(m => m.UserId == userId && m.Type == CompanyType.Seconded);
            if (member is null) return;
            foreach (var project in _projects)
                foreach (var joined in project.Members.Where(m => m.IsActive && m.CompanyMemberId == member.Id).ToList())
                {
                    foreach (var workspace in project.Repository?.Workspaces.Where(w => w.MemberId == joined.Id)
                             ?? Enumerable.Empty<LocalProjectWorkspace>())
                        workspace.Revoke();
                    joined.Leave();
                }
            member.UpdateStatus(EntityStatus.Paused);
            MarkUpdated();
            SyncChats();
        }
        #endregion

        #region chuyển giao dự án giữa công ty
        internal CompanyProject? OwnedOrDevelopedProject(Guid companyProjectId) => FindProject(companyProjectId);

        /// <summary>Chuyển dự án sang công ty khác. Gọi qua ProjectExchange để kiểm tra hợp đồng.</summary>
        internal ServiceResult MoveProjectTo(Company target, Guid companyProjectId, Guid newOwnerUserId,
            Guid? productOwnerCompanyId, IReadOnlyCollection<ProjectPublication> publications)
        {
            var project = FindProject(companyProjectId);
            var owner = target.FindMember(newOwnerUserId);
            if (project is null || publications is null)
                return ServiceResult.NotFound("Không tìm thấy dự án hoặc dữ liệu tin công khai.");
            if (owner is null)
                return ServiceResult.Failure("Owner mới phải là nhân sự chính thức của công ty nhận.");
            var eligibility = target.ValidateProjectOwner(owner);
            if (!eligibility.IsSuccess) return eligibility;

            var moved = project.TransferTo(target.Id, owner.Id, productOwnerCompanyId);
            if (!moved.IsSuccess) return moved;
            foreach (var publication in publications.Where(p => p.ProjectId == project.ProjectId))
                publication.TransferToCompany(target.Id, newOwnerUserId, productOwnerCompanyId);
            _projects.Remove(project);
            target._projects.Add(project);
            MarkUpdated();
            target.MarkUpdated();
            SyncChats();
            target.SyncChats();
            return ServiceResult.Success();
        }

        private ServiceResult ValidateProjectOwner(CompanyMember owner)
        {
            if (owner.IsIntern || owner.Type == CompanyType.Seconded)
                return ServiceResult.Failure("Thực tập sinh và nhân sự mượn không được làm Owner dự án.");
            if (owner.Type != CompanyType.Owner && !IsInDepartment(owner.Id, DepartmentType.InformationTechnology))
                return ServiceResult.Failure("Owner dự án phải thuộc phòng Kỹ thuật (CNTT - Dự án).");
            return ServiceResult.Success();
        }
        #endregion

        #region thành viên dự án
        public ServiceResult AddProjectMember(Guid userId, Guid companyProjectId, Guid newUserId, ProjectRole role)
        {
            var (p, _) = Authorize(companyProjectId, userId, ProjectRole.Owner, ProjectRole.ProjectManager);
            if (p is null) return ServiceResult.Forbidden(Denied);
            if (p.IsTraining) return ServiceResult.Failure("Dự án training là của riêng một học viên.");
            var member = FindMember(newUserId);
            if (member is null) return ServiceResult.NotFound("Người này chưa thuộc công ty.");
            if (member.Type != CompanyType.Seconded && member.Type != CompanyType.Owner &&
                !IsInDepartment(member.Id, DepartmentType.InformationTechnology))
                return ServiceResult.Failure("Thành viên dự án phải thuộc phòng Kỹ thuật (CNTT - Dự án).");
            if (member.IsIntern)
                return ServiceResult.Failure("Thực tập sinh chỉ làm dự án training riêng.");
            var firstSharedProject = !_projects.Any(x => !x.IsTraining && x.Members.Any(m => m.CompanyMemberId == member.Id));
            if (member.StartsFromLowest && firstSharedProject && role is not (ProjectRole.Backend or ProjectRole.Frontend or ProjectRole.FullStack))
                return ServiceResult.Failure("Nhân sự mới giữ lại phải bắt đầu ở vị trí thấp nhất.");
            return Synced(From(p.AddMember(member.Id, role)));
        }

        internal ServiceResult AddTrainingMentor(Guid companyProjectId, Guid userId)
        {
            var project = FindProject(companyProjectId);
            var member = FindMember(userId);
            return project is { IsTraining: true } && member is not null
                ? Synced(From(project.AddMember(member.Id, ProjectRole.TechnicalLeader)))
                : ServiceResult.Failure(Denied);
        }

        /// <summary>Tạo dự án training riêng cho một học viên, kèm kho mã.</summary>
        internal ServiceResult<CompanyProject> CreateTrainingProject(Guid trainerUserId, Guid traineeUserId,
            string title, ProjectStorageProvider provider, string rootRef)
        {
            var trainer = FindMember(trainerUserId);
            var trainee = FindMember(traineeUserId);
            if (!IsOperational || trainer is null || trainee is null)
                return ServiceResult<CompanyProject>.Failure(Denied);

            var created = CompanyProject.Create(Id, title, title, trainer.Id);
            if (!created.IsSuccess || created.Data is null) return created;
            var project = created.Data;

            var joined = project.AddMember(trainee.Id, ProjectRole.FullStack);
            if (!joined.IsSuccess) return joined;
            var repository = project.CreateRepository(provider, rootRef);
            if (!repository.IsSuccess) return ServiceResult<CompanyProject>.Failure(repository.Message);
            var started = project.Project.ChangeStatus(ProjectStatus.InProgress);
            if (!started.IsSuccess) return ServiceResult<CompanyProject>.Failure(started.Message);

            project.MarkTraining();
            _projects.Add(project);
            MarkUpdated();
            SyncChats();
            return created;
        }

        public ServiceResult RemoveProjectMember(Guid userId, Guid companyProjectId, Guid projectMemberId)
        {
            var (p, _) = Authorize(companyProjectId, userId, ProjectRole.Owner, ProjectRole.ProjectManager);
            return p is null ? ServiceResult.Forbidden(Denied) : Synced(From(p.RemoveMember(projectMemberId)));
        }

        public ServiceResult ChangeProjectRole(Guid userId, Guid companyProjectId, Guid projectMemberId, ProjectRole role)
        {
            var (p, _) = Authorize(companyProjectId, userId, ProjectRole.Owner);
            return p is null ? ServiceResult.Forbidden(Denied) : From(p.ChangeRole(projectMemberId, role));
        }

        public ServiceResult ChangeProjectOwner(Guid userId, Guid companyProjectId, Guid newOwnerMemberId)
        {
            var (p, _) = Authorize(companyProjectId, userId, ProjectRole.Owner);
            if (p is null) return ServiceResult.Forbidden(Denied);
            var next = p.Members.FirstOrDefault(m => m.Id == newOwnerMemberId);
            if (_members.Any(m => m.Id == next?.CompanyMemberId && m.Type == CompanyType.Seconded))
                return ServiceResult.Failure("Nhân sự mượn không được làm Owner dự án.");
            return From(p.ChangeOwner(newOwnerMemberId));
        }
        #endregion

        #region milestone và yêu cầu
        private static readonly ProjectRole[] Planners =
            { ProjectRole.Owner, ProjectRole.ProjectManager, ProjectRole.TechnicalLeader };

        private static bool IsClosed(Project project) =>
            project.ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled;

        public ServiceResult AddMilestone(Guid userId, Guid companyProjectId, string title, DateTimeOffset? dueAtUtc)
        {
            var (p, _) = Authorize(companyProjectId, userId, Planners);
            return p is null ? ServiceResult.Forbidden(Denied) : From(p.Project.AddMilestone(title, dueAtUtc));
        }

        public ServiceResult AddRequirement(Guid userId, Guid companyProjectId, Guid milestoneId, string title,
            int weight, Skill? technology = null)
        {
            var (p, _) = Authorize(companyProjectId, userId, Planners);
            if (p is null) return ServiceResult.Forbidden(Denied);
            var milestone = p.Project.Milestones.FirstOrDefault(m => m.Id == milestoneId);
            if (milestone is null || IsClosed(p.Project) || p.IsAccepted(milestoneId)) return ServiceResult.Failure("Không thể thêm yêu cầu.");
            return From(milestone.AddRequirement(title, weight, technology));
        }

        public ServiceResult AssignRequirement(Guid userId, Guid companyProjectId, Guid requirementId, Guid projectMemberId)
        {
            var (p, _) = Authorize(companyProjectId, userId, Planners);
            if (p is null) return ServiceResult.Forbidden(Denied);
            var requirement = FindRequirement(p, requirementId);
            if (requirement is null || IsClosed(p.Project) || !p.Members.Any(m => m.IsActive && m.Id == projectMemberId))
                return ServiceResult.Failure("Yêu cầu hoặc người được giao không hợp lệ.");
            return requirement.Assign(projectMemberId);
        }

        public ServiceResult CompleteRequirement(Guid userId, Guid companyProjectId, Guid requirementId)
        {
            var (p, actor) = Authorize(companyProjectId, userId);
            if (p is null || actor is null) return ServiceResult.Forbidden(Denied);
            var requirement = FindRequirement(p, requirementId);
            if (requirement is null || IsClosed(p.Project)) return ServiceResult.Failure("Không thể hoàn thành yêu cầu.");
            if (requirement.AssigneeMemberId != actor.Id && !Planners.Contains(actor.Role))
                return ServiceResult.Forbidden(Denied);
            return requirement.Complete();
        }

        private static ProjectMilestoneRequirement? FindRequirement(CompanyProject project, Guid requirementId) =>
            project.Project.Milestones.SelectMany(m => m.Requirements).FirstOrDefault(r => r.Id == requirementId);
        #endregion

        #region kho, commit và thăng cấp
        public ServiceResult CreateRepository(Guid userId, Guid companyProjectId, ProjectStorageProvider provider, string rootRef)
        {
            var (p, _) = Authorize(companyProjectId, userId, ProjectRole.Owner);
            return p is null ? ServiceResult.Forbidden(Denied) : p.CreateRepository(provider, rootRef);
        }

        public ServiceResult<ProjectRevision> Commit(Guid userId, Guid companyProjectId, Guid? expectedParentId,
            string message, IReadOnlyCollection<RevisionFile> files)
        {
            var (p, actor) = Authorize(companyProjectId, userId);
            if (p?.Repository is null || actor is null) return ServiceResult<ProjectRevision>.Forbidden(Denied);
            return p.Repository.Commit(actor, expectedParentId, message, files);
        }

        public ServiceResult ReviewRevision(Guid userId, Guid companyProjectId, ProjectRevision revision,
            ProjectEnvironmentType target, RevisionReviewResult result, string? comment)
        {
            var (p, actor) = Authorize(companyProjectId, userId);
            if (p?.Repository is null || actor is null) return ServiceResult.Forbidden(Denied);
            return p.Repository.Review(revision, actor, p.Members, target, result, comment);
        }

        public ServiceResult Promote(Guid userId, Guid companyProjectId, ProjectRevision revision, ProjectEnvironmentType target)
        {
            var (p, actor) = Authorize(companyProjectId, userId);
            if (p?.Repository is null || actor is null) return ServiceResult.Forbidden(Denied);
            return p.Repository.Promote(revision, target, actor);
        }

        public ServiceResult Rollback(Guid userId, Guid companyProjectId, ProjectRevision revision)
        {
            var (p, actor) = Authorize(companyProjectId, userId);
            if (p?.Repository is null || actor is null) return ServiceResult.Forbidden(Denied);
            return p.Repository.Rollback(revision, actor);
        }
        #endregion

        #region workspace và che commit
        public ServiceResult<LocalProjectWorkspace> RegisterWorkspace(Guid userId, Guid companyProjectId, string deviceName)
        {
            var (p, actor) = AuthorizeRead(companyProjectId, userId);
            if (p?.Repository is null || actor is null) return ServiceResult<LocalProjectWorkspace>.Forbidden(Denied);
            return p.Repository.RegisterWorkspace(actor, deviceName);
        }

        public ServiceResult SyncWorkspace(Guid userId, Guid companyProjectId, Guid workspaceId, ProjectRevision revision)
        {
            var (p, actor) = AuthorizeRead(companyProjectId, userId);
            var workspace = p?.Repository?.Workspaces.FirstOrDefault(w => w.Id == workspaceId);
            if (actor is null || workspace is null || workspace.MemberId != actor.Id) return ServiceResult.Forbidden(Denied);
            if (revision is null || revision.RepositoryId != workspace.RepositoryId || revision.IsRedacted)
                return ServiceResult.Failure("Commit không hợp lệ.");
            return workspace.Sync(revision.Id);
        }

        public ServiceResult RevokeWorkspace(Guid userId, Guid companyProjectId, Guid workspaceId)
        {
            var (p, actor) = AuthorizeRead(companyProjectId, userId);
            var workspace = p?.Repository?.Workspaces.FirstOrDefault(w => w.Id == workspaceId);
            if (actor is null || workspace is null || (workspace.MemberId != actor.Id && actor.Role != ProjectRole.Owner))
                return ServiceResult.Forbidden(Denied);
            workspace.Revoke();
            return ServiceResult.Success();
        }

        public ServiceResult RedactRevision(Guid userId, Guid companyProjectId, ProjectRevision revision)
        {
            var (p, _) = Authorize(companyProjectId, userId, ProjectRole.Owner);
            if (p?.Repository is null || revision is null || revision.RepositoryId != p.Repository.Id)
                return ServiceResult.Forbidden(Denied);
            return revision.Redact();
        }
        #endregion


}
