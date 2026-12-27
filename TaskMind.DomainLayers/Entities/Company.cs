using System.Linq;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities
{
    #region company
    public class Company : EntityBase
    {
        public string CompanyName { get; private set; } = string.Empty;
        public string TaxCode { get; private set; } = string.Empty;
        public Address Address { get; private set; } = new Address();
        public string Email { get; private set; } = string.Empty;
        public string Phone { get; private set; } = string.Empty;
        public DateTime JoinDate { get; private set; }

        public Guid RequestedByUserId { get; private set; }
        [ForeignKey(nameof(RequestedByUserId))]
        public User RequestedByUser { get; private set; } = null!;

        private Company() { }

        private Company(string companyName, string taxCode, string email, string phone,
                Address address, Guid requestedByUserId)
    : base(EntityStatus.Pending)
        {
            CompanyName = companyName;
            TaxCode = taxCode;
            Email = email;
            Phone = phone;
            Address = address;
            JoinDate = DateTime.UtcNow;
            RequestedByUserId = requestedByUserId;
        }



        #region đăng ký và trạng thái công ty
        /// <summary>Đăng ký công ty mới, chờ duyệt.</summary>
        public static ServiceResult<Company> Create(string companyName, string taxCode,
            string email, string phone, Address address, Guid requestedByUserId)
        {
            if (string.IsNullOrWhiteSpace(companyName))
                return ServiceResult<Company>.Failure("Tên công ty không được để trống.");
            if (string.IsNullOrWhiteSpace(taxCode))
                return ServiceResult<Company>.Failure("Mã số thuế không được để trống.");
            if (string.IsNullOrWhiteSpace(email))
                return ServiceResult<Company>.Failure("Email không được để trống.");
            if (string.IsNullOrWhiteSpace(phone))
                return ServiceResult<Company>.Failure("Số điện thoại không được để trống.");
            if (address is null)
                return ServiceResult<Company>.Failure("Địa chỉ không được để trống.");
            if (requestedByUserId == Guid.Empty)
                return ServiceResult<Company>.Failure("Người yêu cầu không hợp lệ.");

            return ServiceResult<Company>.Success(new Company(companyName.Trim(), taxCode.Trim(),
                email.Trim(), phone.Trim(), address, requestedByUserId));
        }

        /// <summary>Duyệt yêu cầu đăng ký công ty.</summary>
        public ServiceResult Approve(bool isPlatformAdmin)
        {
            if (!isPlatformAdmin) return ServiceResult.Forbidden("Chỉ quản trị viên nền tảng được duyệt.");
            if (Status != EntityStatus.Pending)
                return ServiceResult.Conflict("Chỉ duyệt được công ty đang chờ xác nhận.");

            var founder = CompanyMember.AddMember(RequestedByUserId, Id, CompanyType.Owner);
            if (!founder.IsSuccess || founder.Data is null) return ServiceResult.Failure("Không thể tạo Owner công ty.");
            _members.Add(founder.Data);
            return UpdateStatus(EntityStatus.Active);
        }

        public ServiceResult RejectRegistration(bool isPlatformAdmin)
        {
            if (!isPlatformAdmin) return ServiceResult.Forbidden("Chỉ quản trị viên nền tảng được từ chối.");
            if (Status != EntityStatus.Pending)
                return ServiceResult.Failure("Chỉ yêu cầu đăng ký đang chờ mới có thể bị từ chối.");
            return UpdateStatus(EntityStatus.Deleted);
        }

        public ServiceResult Suspend()
        {
            if (Status != Enums.EntityStatus.Active)
                return ServiceResult.Failure("Chỉ công ty đang hoạt động mới có thể tạm ngưng.");
            return UpdateStatus(EntityStatus.Blocked);
        }

        public ServiceResult Reactivate()
        {
            if (Status != EntityStatus.Blocked)
                return ServiceResult.Failure("Chỉ công ty đang tạm ngưng mới có thể mở lại.");
            return UpdateStatus(EntityStatus.Active);
        }
        #endregion

        #region phụ thuộc và truy vấn
        private readonly List<CompanyMember> _members = new();
        public IReadOnlyCollection<CompanyMember> Members => _members.AsReadOnly();
        private readonly List<CompanyProject> _projects = new();
        public IReadOnlyCollection<CompanyProject> Projects => _projects.AsReadOnly();

        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        /// <summary>Đang chờ giải thể thì dữ liệu chỉ đọc.</summary>
        private bool IsOperational => Status == EntityStatus.Active && DissolutionRequestedAt is null;

        private bool HasCompanyRole(Guid userId, params CompanyType[] types) =>
            IsOperational && FindMember(userId) is { } m && types.Contains(m.Type);

        private bool IsOwner(Guid userId) => HasCompanyRole(userId, CompanyType.Owner);

        private bool IsAdmin(Guid userId) => HasCompanyRole(userId, CompanyType.Owner, CompanyType.Admin);

        private bool CanManageMembers(Guid userId) => IsAdmin(userId) || HasCompanyRole(userId, CompanyType.HR);

        /// <summary>Không ai quản lý được Owner; chỉ Owner quản lý được Admin.</summary>
        private bool CanManage(Guid actorId, CompanyMember target) =>
            target.Type != CompanyType.Owner &&
            (target.Type == CompanyType.Admin ? IsOwner(actorId) : CanManageMembers(actorId));

        private CompanyMember? FindMember(Guid userId) =>
            _members.FirstOrDefault(m => m.UserId == userId && m.Status == EntityStatus.Active);

        private CompanyProject? FindProject(Guid companyProjectId) =>
            _projects.FirstOrDefault(p => p.Id == companyProjectId && p.Status == EntityStatus.Active);

        /// <summary>Lấy dự án và tư cách thành viên của người thao tác; roles rỗng nghĩa là mọi vai trò.</summary>
        private (CompanyProject? Project, CompanyProjectMember? Actor) Authorize(
            Guid companyProjectId, Guid userId, params ProjectRole[] roles) =>
            IsOperational ? AuthorizeRead(companyProjectId, userId, roles) : (null, null);

        /// <summary>Dùng cho thao tác tải dữ liệu, vẫn cho phép khi chờ giải thể.</summary>
        private (CompanyProject? Project, CompanyProjectMember? Actor) AuthorizeRead(
            Guid companyProjectId, Guid userId, params ProjectRole[] roles)
        {
            var project = FindProject(companyProjectId);
            var member = FindMember(userId);
            if (Status != EntityStatus.Active || project is null || member is null) return (null, null);
            var actor = project.Members.FirstOrDefault(m => m.IsActive && m.CompanyMemberId == member.Id);
            if (actor is null || (roles.Length > 0 && !roles.Contains(actor.Role))) return (null, null);
            return (project, actor);
        }

        private static ServiceResult From<T>(ServiceResult<T> r) =>
            r.IsSuccess ? ServiceResult.Success(r.Message) : ServiceResult.Failure(r.Message);
        #endregion

        #region thành viên công ty
        public ServiceResult AddMember(Guid actorUserId, Guid userId, CompanyType type)
        {
            if (!CanManageMembers(actorUserId) || (type == CompanyType.Admin && !IsOwner(actorUserId)))
                return ServiceResult.Forbidden(Denied);
            if (type is CompanyType.None or CompanyType.Owner || !Enum.IsDefined(type))
                return ServiceResult.Failure("Vai trò công ty không hợp lệ.");
            var existing = _members.FirstOrDefault(m => m.UserId == userId);
            if (existing is not null)
            {
                if (existing.Status == EntityStatus.Active) return ServiceResult.Conflict("Người này đã là thành viên.");
                if (!CanManage(actorUserId, existing)) return ServiceResult.Forbidden(Denied);
                existing.ChangeType(type);
                return existing.UpdateStatus(EntityStatus.Active);
            }
            var created = CompanyMember.AddMember(userId, Id, type);
            if (!created.IsSuccess || created.Data is null) return ServiceResult.Failure("Thông tin thành viên không hợp lệ.");
            _members.Add(created.Data);
            MarkUpdated();
            return ServiceResult.Success();
        }

        public ServiceResult ChangeMemberType(Guid actorUserId, Guid userId, CompanyType type)
        {
            if (!IsAdmin(actorUserId)) return ServiceResult.Forbidden(Denied);
            var member = FindMember(userId);
            if (member is null) return ServiceResult.NotFound();
            if (!CanManage(actorUserId, member) || (type == CompanyType.Admin && !IsOwner(actorUserId)))
                return ServiceResult.Forbidden(Denied);
            if (type is CompanyType.None or CompanyType.Owner || !Enum.IsDefined(type))
                return ServiceResult.Failure("Vai trò không hợp lệ. Đổi Owner bằng TransferOwnership.");
            member.ChangeType(type);
            return ServiceResult.Success();
        }

        public ServiceResult RemoveMember(Guid actorUserId, Guid userId)
        {
            if (!CanManageMembers(actorUserId)) return ServiceResult.Forbidden(Denied);
            var member = FindMember(userId);
            if (member is null) return ServiceResult.NotFound();
            return CanManage(actorUserId, member) ? Detach(member) : ServiceResult.Forbidden(Denied);
        }

        public ServiceResult AllowMemberLeave(Guid adminUserId, Guid userId)
        {
            if (!CanManageMembers(adminUserId)) return ServiceResult.Forbidden(Denied);
            var member = FindMember(userId);
            if (member is null) return ServiceResult.NotFound();
            if (!CanManage(adminUserId, member)) return ServiceResult.Forbidden(Denied);
            member.AllowLeave();
            return ServiceResult.Success();
        }

        public ServiceResult LeaveCompany(Guid userId)
        {
            if (!IsOperational) return ServiceResult.Forbidden(Denied);
            var member = FindMember(userId);
            if (member is null) return ServiceResult.NotFound();
            return member.CanLeave ? Detach(member) : ServiceResult.Forbidden("Bạn chưa được phép rời công ty.");
        }

        private ServiceResult Detach(CompanyMember member)
        {
            if (member.Type == CompanyType.Owner)
                return ServiceResult.Conflict("Cần chuyển quyền sở hữu công ty trước.");
            var joined = _projects.SelectMany(p => p.Members)
                .Where(m => m.IsActive && m.CompanyMemberId == member.Id).ToList();
            if (joined.Any(m => m.Role == ProjectRole.Owner))
                return ServiceResult.Conflict("Cần chuyển quyền Owner trước.");
            joined.ForEach(m => m.Leave());
            return member.UpdateStatus(EntityStatus.Paused);
        }
        #endregion

        #region chuyển giao quyền sở hữu
        public static readonly TimeSpan TransferLifetime = TimeSpan.FromDays(7);
        public Guid? PendingOwnerUserId { get; private set; }
        [ForeignKey(nameof(PendingOwnerUserId))]
        public User? PendingOwnerUser { get; private set; }
        public DateTime? TransferExpiresAt { get; private set; }

        private readonly List<OwnershipTransfer> _ownershipHistory = new();
        public IReadOnlyCollection<OwnershipTransfer> OwnershipHistory => _ownershipHistory.AsReadOnly();

        public ServiceResult RequestOwnershipTransfer(Guid ownerUserId, Guid newOwnerUserId)
        {
            if (!IsOwner(ownerUserId)) return ServiceResult.Forbidden(Denied);
            if (ownerUserId == newOwnerUserId) return ServiceResult.Conflict("Người này đang là Owner.");
            if (FindMember(newOwnerUserId) is null)
                return ServiceResult.NotFound("Người nhận phải là thành viên công ty.");
            PendingOwnerUserId = newOwnerUserId;
            TransferExpiresAt = DateTime.UtcNow.Add(TransferLifetime);
            MarkUpdated();
            return ServiceResult.Success();
        }

        public ServiceResult AcceptOwnershipTransfer(Guid userId)
        {
            if (!IsOperational || PendingOwnerUserId != userId) return ServiceResult.Forbidden(Denied);
            if (TransferExpiresAt < DateTime.UtcNow) return ServiceResult.Failure("Yêu cầu đã hết hạn.");
            var next = FindMember(userId);
            return next is null ? ServiceResult.NotFound() : ApplyTransfer(next, null, null);
        }

        /// <summary>Owner hủy yêu cầu, hoặc người nhận từ chối.</summary>
        public ServiceResult CancelOwnershipTransfer(Guid userId)
        {
            if (PendingOwnerUserId is null || (PendingOwnerUserId != userId && !IsOwner(userId)))
                return ServiceResult.Forbidden(Denied);
            ClearPendingTransfer();
            return ServiceResult.Success();
        }

        public ServiceResult ForceTransferOwnership(bool isPlatformAdmin, Guid platformAdminId,
            Guid newOwnerUserId, string reason)
        {
            if (!isPlatformAdmin || platformAdminId == Guid.Empty) return ServiceResult.Forbidden(Denied);
            if (Status is not (EntityStatus.Active or EntityStatus.Blocked) || string.IsNullOrWhiteSpace(reason))
                return ServiceResult.Failure("Cần công ty còn tồn tại và lý do chuyển quyền.");
            var next = FindMember(newOwnerUserId);
            if (next is null) return ServiceResult.NotFound("Người nhận phải là thành viên công ty.");
            if (next.Type == CompanyType.Owner) return ServiceResult.Conflict("Người này đang là Owner.");
            return ApplyTransfer(next, platformAdminId, reason.Trim());
        }

        private ServiceResult ApplyTransfer(CompanyMember next, Guid? forcedByUserId, string? reason)
        {
            var current = _members.FirstOrDefault(m => m.Type == CompanyType.Owner && m.Status == EntityStatus.Active);
            current?.ChangeType(CompanyType.Admin);
            next.ChangeType(CompanyType.Owner);
            _ownershipHistory.Add(new OwnershipTransfer(Id, current?.UserId, next.UserId, forcedByUserId, reason));
            ClearPendingTransfer();
            return ServiceResult.Success();
        }

        private void ClearPendingTransfer()
        {
            PendingOwnerUserId = null;
            TransferExpiresAt = null;
            MarkUpdated();
        }
        #endregion

        #region giải thể
        public static readonly TimeSpan DissolutionGracePeriod = TimeSpan.FromDays(30);
        public DateTime? DissolutionRequestedAt { get; private set; }

        public ServiceResult RequestDissolution(Guid ownerUserId)
        {
            if (!IsOwner(ownerUserId)) return ServiceResult.Forbidden(Denied);
            ClearPendingTransfer();
            DissolutionRequestedAt = DateTime.UtcNow;
            return ServiceResult.Success();
        }

        public ServiceResult CancelDissolution(Guid ownerUserId)
        {
            if (Status != EntityStatus.Active || DissolutionRequestedAt is null ||
                FindMember(ownerUserId)?.Type != CompanyType.Owner)
                return ServiceResult.Forbidden(Denied);
            DissolutionRequestedAt = null;
            MarkUpdated();
            return ServiceResult.Success();
        }

        /// <summary>Do tác vụ nền gọi khi hết thời gian chờ. Cần load đủ dự án, thành viên và workspace.</summary>
        public ServiceResult FinalizeDissolution(DateTime utcNow)
        {
            if (Status == EntityStatus.Deleted || DissolutionRequestedAt is null ||
                utcNow < DissolutionRequestedAt.Value.Add(DissolutionGracePeriod))
                return ServiceResult.Failure("Công ty chưa đến hạn giải thể.");
            foreach (var project in _projects)
            {
                if (project.Project.ProjectStatus is not (ProjectStatus.Completed or ProjectStatus.Cancelled))
                    project.Project.ChangeStatus(ProjectStatus.Cancelled);
                foreach (var member in project.Members.Where(m => m.IsActive)) member.Leave();
                foreach (var workspace in project.Repository?.Workspaces ?? Array.Empty<LocalProjectWorkspace>())
                    workspace.Revoke();
            }
            foreach (var member in _members.Where(m => m.Status == EntityStatus.Active))
                member.UpdateStatus(EntityStatus.Paused);
            return UpdateStatus(EntityStatus.Deleted);
        }
        #endregion

        #region dự án
        public ServiceResult<CompanyProject> CreateProject(Guid adminUserId, Guid ownerUserId, string title, string description)
        {
            if (!IsAdmin(adminUserId) && !HasCompanyRole(adminUserId, CompanyType.PM))
                return ServiceResult<CompanyProject>.Forbidden(Denied);
            var owner = FindMember(ownerUserId);
            if (owner is null) return ServiceResult<CompanyProject>.NotFound("Owner phải là thành viên công ty.");
            var created = CompanyProject.Create(Id, title, description, owner.Id);
            if (created.IsSuccess && created.Data is not null)
            {
                _projects.Add(created.Data);
                MarkUpdated();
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
            return p is null ? ServiceResult.Forbidden(Denied) : From(p.Project.ChangeStatus(status));
        }
        #endregion

        #region thành viên dự án
        public ServiceResult AddProjectMember(Guid userId, Guid companyProjectId, Guid newUserId, ProjectRole role)
        {
            var (p, _) = Authorize(companyProjectId, userId, ProjectRole.Owner, ProjectRole.ProjectManager);
            if (p is null) return ServiceResult.Forbidden(Denied);
            var member = FindMember(newUserId);
            return member is null
                ? ServiceResult.NotFound("Người này chưa thuộc công ty.")
                : From(p.AddMember(member.Id, role));
        }

        public ServiceResult RemoveProjectMember(Guid userId, Guid companyProjectId, Guid projectMemberId)
        {
            var (p, _) = Authorize(companyProjectId, userId, ProjectRole.Owner, ProjectRole.ProjectManager);
            return p is null ? ServiceResult.Forbidden(Denied) : From(p.RemoveMember(projectMemberId));
        }

        public ServiceResult ChangeProjectRole(Guid userId, Guid companyProjectId, Guid projectMemberId, ProjectRole role)
        {
            var (p, _) = Authorize(companyProjectId, userId, ProjectRole.Owner);
            return p is null ? ServiceResult.Forbidden(Denied) : From(p.ChangeRole(projectMemberId, role));
        }

        public ServiceResult ChangeProjectOwner(Guid userId, Guid companyProjectId, Guid newOwnerMemberId)
        {
            var (p, _) = Authorize(companyProjectId, userId, ProjectRole.Owner);
            return p is null ? ServiceResult.Forbidden(Denied) : From(p.ChangeOwner(newOwnerMemberId));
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

        public ServiceResult AddRequirement(Guid userId, Guid companyProjectId, Guid milestoneId, string title, int weight)
        {
            var (p, _) = Authorize(companyProjectId, userId, Planners);
            if (p is null) return ServiceResult.Forbidden(Denied);
            var milestone = p.Project.Milestones.FirstOrDefault(m => m.Id == milestoneId);
            if (milestone is null || IsClosed(p.Project)) return ServiceResult.Failure("Không thể thêm yêu cầu.");
            return From(milestone.AddRequirement(title, weight));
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
    #endregion

    #region ownership transfer
    /// <summary>Lịch sử chuyển quyền sở hữu công ty.</summary>
    public class OwnershipTransfer : EntityBase
    {
        public Guid CompanyId { get; private set; }
        [ForeignKey(nameof(CompanyId))]
        public Company Company { get; private set; } = null!;
        public Guid? FromUserId { get; private set; }
        [ForeignKey(nameof(FromUserId))]
        public User? FromUser { get; private set; }
        public Guid ToUserId { get; private set; }
        [ForeignKey(nameof(ToUserId))]
        public User ToUser { get; private set; } = null!;
        public Guid? ForcedByUserId { get; private set; }
        [ForeignKey(nameof(ForcedByUserId))]
        public User? ForcedByUser { get; private set; }
        public string? Reason { get; private set; }

        private OwnershipTransfer() { }
        internal OwnershipTransfer(Guid companyId, Guid? fromUserId, Guid toUserId, Guid? forcedByUserId, string? reason)
        {
            CompanyId = companyId;
            FromUserId = fromUserId;
            ToUserId = toUserId;
            ForcedByUserId = forcedByUserId;
            Reason = reason;
        }
    }
    #endregion

    #region company member
    public class CompanyMember : EntityBase
    {
        public Guid UserId { get; private set; }
        public Guid CompanyId { get; private set; }
        public CompanyType Type { get; private set; } = CompanyType.None;
        [ForeignKey(nameof(User))]
        public User User { get; private set; } = null!;
        [ForeignKey(nameof(Company))]
        public Company Company { get; private set; } = null!;
        public bool CanLeave { get; private set; } = false;

        private CompanyMember() { }

        private CompanyMember(Guid userId, Guid companyId, CompanyType type)
        {
            UserId = userId;
            CompanyId = companyId;
            Type = type;
            CanLeave = false;
        }

        internal static ServiceResult<CompanyMember> AddMember(Guid userId, Guid companyId, CompanyType type)
        {
            if (userId.Equals(Guid.Empty)) return ServiceResult<CompanyMember>.Failure("");
            if (companyId.Equals(Guid.Empty)) return ServiceResult<CompanyMember>.Failure("");
            if (type.Equals(CompanyType.None)) return ServiceResult<CompanyMember>.Failure("");
            return ServiceResult<CompanyMember>.Success(new CompanyMember(userId, companyId, type));
        }

        internal void ChangeType(CompanyType type) { Type = type; MarkUpdated(); }

        internal void AllowLeave() { CanLeave = true; MarkUpdated(); }

        internal ServiceResult<CompanyMember> LeaveCompany()
        {
            if (!CanLeave) return ServiceResult<CompanyMember>.Failure();
            if (Status != EntityStatus.Active)
                return ServiceResult<CompanyMember>.Failure("");
            UpdateStatus(EntityStatus.Paused);
            return ServiceResult<CompanyMember>.Success(this);
        }


    }
    #endregion

    #region company project
    public class CompanyProject : EntityBase
    {
        public Guid ProjectId { get; private set; }
        public Guid CompanyId { get; private set; }

        [ForeignKey(nameof(Company))]
        public Company Company { get; private set; } = null!;
        [ForeignKey(nameof(Project))]
        public Project Project { get; private set; } = null!;

        private readonly List<CompanyProjectMember> _members = new();
        public IReadOnlyCollection<CompanyProjectMember> Members => _members.AsReadOnly();

        private CompanyProject() { }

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
    #endregion

    #region company project member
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

    #endregion

}