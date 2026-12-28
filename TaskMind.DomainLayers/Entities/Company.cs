using System.Linq;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;
using System.Net.Http.Headers;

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

        /// <summary>Cho module khác hỏi vai trò; công ty không hoạt động thì luôn false.</summary>
        internal bool HasRole(Guid userId, params CompanyType[] types) => HasCompanyRole(userId, types);

        internal bool IsWorkingMember(Guid userId) => IsOperational && FindMember(userId) is not null;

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
            if (type is CompanyType.None or CompanyType.Owner or CompanyType.Seconded || !Enum.IsDefined(type))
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
            if (type is CompanyType.None or CompanyType.Owner or CompanyType.Seconded || !Enum.IsDefined(type) ||
                member.Type == CompanyType.Seconded)
                return ServiceResult.Failure("Vai trò không hợp lệ. Đổi Owner bằng TransferOwnership.");
            if (member.Type == CompanyType.Intern && type is not (CompanyType.Intern or CompanyType.Staff))
                return ServiceResult.Failure("Thực tập sinh được giữ lại phải bắt đầu ở vị trí Staff.");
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
            if (next.Type is CompanyType.Intern or CompanyType.Seconded)
                return ServiceResult.Failure("Không thể chuyển quyền sở hữu cho thực tập sinh.");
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
                // Dự án đang làm thuê thuộc công ty khác: giữ nguyên trạng thái để chủ sản phẩm nhận lại
                if (!project.IsOutsourced &&
                    project.Project.ProjectStatus is not (ProjectStatus.Completed or ProjectStatus.Cancelled))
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
            if (owner.Type is CompanyType.Intern or CompanyType.Seconded)
                return ServiceResult<CompanyProject>.Failure("Thực tập sinh và nhân sự mượn không được làm Owner dự án.");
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
        }
        #endregion

        #region chuyển giao dự án giữa công ty
        internal CompanyProject? OwnedOrDevelopedProject(Guid companyProjectId) => FindProject(companyProjectId);

        /// <summary>Chuyển dự án sang công ty khác. Gọi qua ProjectExchange để kiểm tra hợp đồng.</summary>
        internal ServiceResult MoveProjectTo(Company target, Guid companyProjectId, Guid newOwnerUserId,
            Guid? productOwnerCompanyId)
        {
            var project = FindProject(companyProjectId);
            var owner = target.FindMember(newOwnerUserId);
            if (project is null) return ServiceResult.NotFound("Không tìm thấy dự án.");
            if (owner is null || owner.Type is CompanyType.Intern or CompanyType.Seconded)
                return ServiceResult.Failure("Owner mới phải là nhân sự chính thức của công ty nhận.");

            var moved = project.TransferTo(target.Id, owner.Id, productOwnerCompanyId);
            if (!moved.IsSuccess) return moved;
            _projects.Remove(project);
            target._projects.Add(project);
            MarkUpdated();
            target.MarkUpdated();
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
            if (member.Type == CompanyType.Intern)
                return ServiceResult.Failure("Thực tập sinh chỉ làm dự án training riêng.");
            var firstSharedProject = !_projects.Any(x => !x.IsTraining && x.Members.Any(m => m.CompanyMemberId == member.Id));
            if (member.StartsFromLowest && firstSharedProject && role is not (ProjectRole.Backend or ProjectRole.Frontend or ProjectRole.FullStack))
                return ServiceResult.Failure("Nhân sự mới giữ lại phải bắt đầu ở vị trí thấp nhất.");
            return From(p.AddMember(member.Id, role));
        }

        internal ServiceResult AddTrainingMentor(Guid companyProjectId, Guid userId)
        {
            var project = FindProject(companyProjectId);
            var member = FindMember(userId);
            return project is { IsTraining: true } && member is not null
                ? From(project.AddMember(member.Id, ProjectRole.TechnicalLeader))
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
            return created;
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

        public ServiceResult AddRequirement(Guid userId, Guid companyProjectId, Guid milestoneId, string title, int weight)
        {
            var (p, _) = Authorize(companyProjectId, userId, Planners);
            if (p is null) return ServiceResult.Forbidden(Denied);
            var milestone = p.Project.Milestones.FirstOrDefault(m => m.Id == milestoneId);
            if (milestone is null || IsClosed(p.Project) || p.IsAccepted(milestoneId)) return ServiceResult.Failure("Không thể thêm yêu cầu.");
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

        /// <summary>Được giữ lại từ thực tập sinh: dự án chung đầu tiên phải ở vị trí thấp nhất.</summary>
        public bool StartsFromLowest { get; private set; }

        internal void ChangeType(CompanyType type)
        {
            if (Type == CompanyType.Intern && type != CompanyType.Intern) StartsFromLowest = true;
            Type = type;
            MarkUpdated();
        }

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

    #region company course lesson
    /// <summary>Bài hướng dẫn của khóa đào tạo.</summary>
    public class CompanyCourseLesson : EntityBase
    {
        public Guid CourseId { get; private set; }
        public int Order { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public string Content { get; private set; } = string.Empty;
        /// <summary>Tệp đính kèm trên kho lưu trữ (nếu có).</summary>
        public string? FileId { get; private set; }

        private CompanyCourseLesson() { }

        internal static CompanyCourseLesson Create(Guid courseId, int order, string title, string content, string? fileId) =>
            new() { CourseId = courseId, Order = order, Title = title, Content = content, FileId = fileId };
    }

    /// <summary>Bài test của khóa. Chỉ bài cuối khóa mới làm thay đổi cấp kỹ năng.</summary>
    public class CompanyCourseTest : EntityBase
    {
        public Guid CourseId { get; private set; }
        public Guid TestPaperId { get; private set; }
        [ForeignKey(nameof(TestPaperId))]
        public TestPaper TestPaper { get; private set; } = null!;
        public bool IsFinal { get; private set; }

        private CompanyCourseTest() { }

        internal static CompanyCourseTest Create(Guid courseId, TestPaper paper, bool isFinal) =>
            new() { CourseId = courseId, TestPaper = paper, TestPaperId = paper.Id, IsFinal = isFinal };

        internal void Replace(TestPaper paper)
        {
            TestPaper = paper;
            TestPaperId = paper.Id;
            MarkUpdated();
        }
    }

    /// <summary>Đánh dấu học viên đã học xong một bài hướng dẫn.</summary>
    public class CompanyLessonCompletion : EntityBase
    {
        public Guid EnrollmentId { get; private set; }
        public Guid LessonId { get; private set; }

        private CompanyLessonCompletion() { }

        internal static CompanyLessonCompletion Create(Guid enrollmentId, Guid lessonId) =>
            new() { EnrollmentId = enrollmentId, LessonId = lessonId };
    }
    #endregion

    #region Company Enrollment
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

        internal ServiceResult<TestAttempt> StartTest(User trainee, TestPaper testPaper, DateTime nowUtc)
        {
            if (HasPassed(testPaper.Id))
                return ServiceResult<TestAttempt>.Failure("Bạn đã đạt bài test này.");
            if (PendingAttempt(testPaper.Id) is not null)
                return ServiceResult<TestAttempt>.Failure("Lượt thi trước chưa có kết quả.");

            var result = TestAttempt.Start(trainee, testPaper, nowUtc);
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
    #endregion

    #region CompanyTraining
    /// <summary>Quyền đào tạo trong công ty: kiểm tra vai trò rồi gọi vào CompanyTrainingCourse.</summary>
    public static class CompanyTraining
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        private static bool BelongsTo(CompanyTrainingCourse course, Company company) =>
            course is not null && company is not null &&
            course.CompanyId == company.Id;

        private static bool IsTrainerOf(Company company, CompanyTrainingCourse course, Guid userId) =>
            BelongsTo(course, company) && course.TrainerUserId == userId &&
            company.HasRole(userId, CompanyType.Trainer);

        private static bool IsAdminOf(Company company, CompanyTrainingCourse course, Guid userId) =>
            BelongsTo(course, company) && company.HasRole(userId, CompanyType.Owner, CompanyType.Admin);

        private static ServiceResult IfTrainer(Company company, CompanyTrainingCourse course, Guid userId,
            Func<ServiceResult> action) =>
            IsTrainerOf(company, course, userId) ? action() : ServiceResult.Forbidden(Denied);

        private static ServiceResult IfAdmin(Company company, CompanyTrainingCourse course, Guid userId,
            Func<ServiceResult> action) =>
            IsAdminOf(company, course, userId) ? action() : ServiceResult.Forbidden(Denied);

        #region Trainer
        public static ServiceResult<CompanyTrainingCourse> CreateCourse(Company company, Guid trainerUserId, Skill skill,
            SkillLevel targetLevel, string title, string content, DateTime dueAtUtc)
        {
            if (company is null || !company.HasRole(trainerUserId, CompanyType.Trainer))
                return ServiceResult<CompanyTrainingCourse>.Failure(Denied);
            return CompanyTrainingCourse.Create(company.Id, trainerUserId, skill,
                targetLevel, title, content, dueAtUtc);
        }

        public static ServiceResult UpdateCourse(Company company, CompanyTrainingCourse course, Guid userId,
            string title, string content, DateTime dueAtUtc) =>
            IfTrainer(company, course, userId, () => course.Update(title, content, dueAtUtc));

        public static ServiceResult SubmitCourse(Company company, CompanyTrainingCourse course, Guid userId) =>
            IfTrainer(company, course, userId, course.SubmitForApproval);

        public static ServiceResult AddLesson(Company company, CompanyTrainingCourse course, Guid userId,
            string title, string content, string? fileId = null) =>
            IfTrainer(company, course, userId, () => course.AddLesson(title, content, fileId));

        public static ServiceResult RemoveLesson(Company company, CompanyTrainingCourse course, Guid userId,
            Guid lessonId) =>
            IfTrainer(company, course, userId, () => course.RemoveLesson(lessonId));

        public static ServiceResult<TestPaper> AddTest(Company company, CompanyTrainingCourse course, Guid userId,
            Skill skill, string title, int durationMinutes, decimal passPercent, bool isFinal) =>
            IsTrainerOf(company, course, userId)
                ? course.AddTest(skill, title, durationMinutes, passPercent, isFinal)
                : ServiceResult<TestPaper>.Failure(Denied);

        public static ServiceResult<TestPaper> ReplaceTest(Company company, CompanyTrainingCourse course, Guid userId,
            Guid testPaperId, Skill skill, string title, int durationMinutes, decimal passPercent) =>
            IsTrainerOf(company, course, userId)
                ? course.ReplaceTest(testPaperId, skill, title, durationMinutes, passPercent)
                : ServiceResult<TestPaper>.Failure(Denied);

        public static ServiceResult AddQuestion(Company company, CompanyTrainingCourse course, Guid userId,
            Guid testPaperId, string content, QuestionType type, decimal points,
            IReadOnlyCollection<(string Content, bool IsCorrect)>? options = null) =>
            IfTrainer(company, course, userId,
                () => course.AddQuestion(testPaperId, content, type, points, options));

        public static ServiceResult RemoveQuestion(Company company, CompanyTrainingCourse course, Guid userId,
            Guid testPaperId, Guid questionId) =>
            IfTrainer(company, course, userId, () => course.RemoveQuestion(testPaperId, questionId));

        public static ServiceResult Grade(Company company, CompanyTrainingCourse course, Guid userId, User trainee,
            Guid testPaperId, Guid questionId, decimal score) =>
            IfTrainer(company, course, userId, () => course.Grade(trainee, testPaperId, questionId, score));

        public static ServiceResult CloseCourse(Company company, CompanyTrainingCourse course, Guid userId) =>
            IfTrainer(company, course, userId, () =>
            {
                var result = course.Close();
                return result.IsSuccess
                    ? EndProjects(company, course, userId, ProjectStatus.Completed)
                    : result;
            });

        private static ServiceResult EndProjects(Company company, CompanyTrainingCourse course, Guid trainerUserId,
            ProjectStatus status)
        {
            foreach (var projectId in course.Enrollments.Select(e => e.CompanyProjectId).OfType<Guid>())
            {
                var result = company.ChangeProjectStatus(trainerUserId, projectId, status);
                if (!result.IsSuccess) return result;
            }
            return ServiceResult.Success();
        }
        #endregion

        #region Owner/Admin
        /// <summary>Duyệt khóa và chọn nơi lưu mã nguồn. Dự án được tạo khi ghi danh.</summary>
        public static ServiceResult ApproveCourse(Company company, CompanyTrainingCourse course, Guid userId,
            ProjectStorageProvider provider, string storageRootRef) =>
            IfAdmin(company, course, userId, () =>
            {
                if (!Enum.IsDefined(provider) || string.IsNullOrWhiteSpace(storageRootRef))
                    return ServiceResult.Failure("Thông tin kho không hợp lệ.");
                var result = course.Approve();
                if (result.IsSuccess) course.SetStorage(provider, storageRootRef.Trim());
                return result;
            });

        public static ServiceResult ReturnCourse(Company company, CompanyTrainingCourse course, Guid userId,
            string reason) =>
            IfAdmin(company, course, userId, () => course.Return(reason));

        public static ServiceResult CancelCourse(Company company, CompanyTrainingCourse course, Guid userId) =>
            IfAdmin(company, course, userId, () =>
            {
                var result = course.Cancel();
                return result.IsSuccess
                    ? EndProjects(company, course, course.TrainerUserId, ProjectStatus.Cancelled)
                    : result;
            });

        public static ServiceResult AssignTrainer(Company company, CompanyTrainingCourse course, Guid userId,
            Guid newTrainerUserId) =>
            IfAdmin(company, course, userId, () =>
            {
                if (!company.HasRole(newTrainerUserId, CompanyType.Trainer))
                    return ServiceResult.Failure("Người nhận phải là Trainer của công ty.");

                var oldTrainerUserId = course.TrainerUserId;
                if (oldTrainerUserId == newTrainerUserId)
                    return ServiceResult.Conflict("Người này đang phụ trách khóa.");

                var result = course.ChangeTrainer(newTrainerUserId);
                if (!result.IsSuccess) return result;
                foreach (var projectId in course.Enrollments.Select(e => e.CompanyProjectId).OfType<Guid>())
                {
                    var moved = HandOverProject(company, projectId, oldTrainerUserId, newTrainerUserId);
                    if (!moved.IsSuccess) return moved;
                }
                return result;
            });

        private static ServiceResult HandOverProject(Company company, Guid projectId, Guid fromUserId, Guid toUserId)
        {
            var added = company.AddTrainingMentor(projectId, toUserId);
            if (!added.IsSuccess) return added;

            var from = FindProjectMember(company, projectId, fromUserId)!;
            var to = FindProjectMember(company, projectId, toUserId)!;
            var changed = company.ChangeProjectOwner(fromUserId, projectId, to.Id);
            return changed.IsSuccess ? company.RemoveProjectMember(toUserId, projectId, from.Id) : changed;
        }

        private static CompanyProjectMember? FindProjectMember(Company company, Guid projectId, Guid userId)
        {
            var member = company.Members.FirstOrDefault(m => m.UserId == userId);
            return company.Projects.FirstOrDefault(p => p.Id == projectId)?.Members
                .FirstOrDefault(m => m.IsActive && m.CompanyMemberId == member?.Id);
        }
        #endregion

        #region ghi danh
        /// <summary>Trainer phụ trách hoặc HR ghi danh thành viên công ty.</summary>
        public static ServiceResult Enroll(Company company, CompanyTrainingCourse course, Guid actorUserId,
            User trainee, DateTime nowUtc)
        {
            if (!BelongsTo(course, company) ||
                !(IsTrainerOf(company, course, actorUserId) || company.HasRole(actorUserId, CompanyType.HR)))
                return ServiceResult.Forbidden(Denied);
            if (trainee is null || !company.IsWorkingMember(trainee.Id))
                return ServiceResult.Failure("Học viên phải là thành viên đang hoạt động của công ty.");
            var result = course.Enroll(trainee, nowUtc);
            if (!result.IsSuccess) return result;

            var project = company.CreateTrainingProject(course.TrainerUserId, trainee.Id,
                $"Training: {course.Title}", course.StorageProvider,
                $"{course.StorageRootRef}/{course.Id:N}/{trainee.Id:N}");
            if (!project.IsSuccess) return ServiceResult.Failure(project.Message);

            course.AttachProject(trainee.Id, project.Data!.Id);
            return result;
        }
        #endregion

        #region mã nguồn học viên
        /// <summary>Học viên commit vào dự án training của riêng mình.</summary>
        public static ServiceResult<ProjectRevision> CommitCode(Company company, CompanyTrainingCourse course,
            Guid traineeUserId, Guid? expectedParentId, string message, IReadOnlyCollection<RevisionFile> files)
        {
            if (!BelongsTo(course, company) || course.Progress != CourseStatus.Open ||
                course.ProjectOf(traineeUserId) is not { } projectId)
                return ServiceResult<ProjectRevision>.Failure(Denied);
            return company.Commit(traineeUserId, projectId, expectedParentId, message, files);
        }
        #endregion

        #region thay đổi nhân sự
        // Gọi qua đây thay vì gọi thẳng Company để không bỏ rơi khóa đang phụ trách.
        // courses: các khóa chưa kết thúc của công ty.
        public static ServiceResult ChangeMemberType(Company company, IEnumerable<CompanyTrainingCourse> courses,
            Guid actorUserId, Guid userId, CompanyType type) =>
            type != CompanyType.Trainer && IsResponsible(company, courses, userId)
                ? NeedHandover()
                : company.ChangeMemberType(actorUserId, userId, type);

        public static ServiceResult RemoveMember(Company company, IEnumerable<CompanyTrainingCourse> courses,
            Guid actorUserId, Guid userId) =>
            IsResponsible(company, courses, userId) ? NeedHandover() : company.RemoveMember(actorUserId, userId);

        public static ServiceResult LeaveCompany(Company company, IEnumerable<CompanyTrainingCourse> courses,
            Guid userId) =>
            IsResponsible(company, courses, userId) ? NeedHandover() : company.LeaveCompany(userId);

        private static bool IsResponsible(Company company, IEnumerable<CompanyTrainingCourse> courses, Guid userId) =>
            courses.Any(c => BelongsTo(c, company) && !c.IsFinished && c.TrainerUserId == userId);

        private static ServiceResult NeedHandover() => ServiceResult.Conflict("Cần bàn giao khóa đào tạo trước.");
        #endregion
    }
    #endregion

    #region Company Training Course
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
            if (IsFinished) return ServiceResult.Conflict("Khóa đã kết thúc.");
            Progress = CourseStatus.Cancelled;
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal ServiceResult Close()
        {
            if (_enrollments.Any(e => e.HasPendingAttempt))
                return ServiceResult.Conflict("Còn bài thi chưa có kết quả.");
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

        public ServiceResult<TestAttempt> StartTest(User trainee, Guid testPaperId, DateTime nowUtc)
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

            return enrollment.StartTest(trainee!, test.TestPaper, nowUtc);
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
    #endregion


    #region recruitment service
    /// <summary>Phân quyền tuyển dụng phía công ty. Thao tác của ứng viên gọi thẳng trên JobPosting.</summary>
    public static class Recruitment
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        private static bool CanRecruit(Company company, Guid userId) =>
            company is not null && company.HasRole(userId, CompanyType.Owner, CompanyType.Admin, CompanyType.HR);

        private static ServiceResult IfRecruiter(Company company, JobPosting posting, Guid actorUserId,
            Func<ServiceResult> action) =>
            posting is not null && CanRecruit(company, actorUserId) && posting.CompanyId == company.Id
                ? action()
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult<JobPosting> CreatePosting(Company company, Guid actorUserId, string title,
            string description, EmploymentType type, int openings, DateTime closesAtUtc) =>
            CanRecruit(company, actorUserId)
                ? JobPosting.Create(company.Id, title, description, type, openings, closesAtUtc)
                : ServiceResult<JobPosting>.Forbidden(Denied);

        public static ServiceResult Publish(Company company, JobPosting posting, Guid actorUserId) =>
            IfRecruiter(company, posting, actorUserId, posting.Publish);

        public static ServiceResult Close(Company company, JobPosting posting, Guid actorUserId) =>
            IfRecruiter(company, posting, actorUserId, posting.Close);

        public static ServiceResult Cancel(Company company, JobPosting posting, Guid actorUserId) =>
            IfRecruiter(company, posting, actorUserId, posting.Cancel);

        /// <summary>Mời phỏng vấn kèm một hoặc nhiều khung giờ để ứng viên chọn.</summary>
        public static ServiceResult InviteToInterview(Company company, JobPosting posting, Guid actorUserId,
            Guid applicationId, Guid interviewerUserId, InterviewMode mode, string location,
            IReadOnlyCollection<DateTime> slotsUtc, int durationMinutes, DateTime nowUtc) =>
            IfRecruiter(company, posting, actorUserId, () =>
                company.IsWorkingMember(interviewerUserId)
                    ? posting.Invite(applicationId, interviewerUserId, mode, location, slotsUtc,
                        durationMinutes, nowUtc)
                    : ServiceResult.Failure("Người phỏng vấn phải là thành viên công ty."));

        public static ServiceResult CancelInterview(Company company, JobPosting posting, Guid actorUserId,
            Guid applicationId, Guid interviewId) =>
            IfRecruiter(company, posting, actorUserId, () => posting.CancelInterview(applicationId, interviewId));

        public static ServiceResult RecordInterviewResult(Company company, JobPosting posting, Guid actorUserId,
            Guid applicationId, Guid interviewId, bool passed, string? note, DateTime nowUtc) =>
            IfRecruiter(company, posting, actorUserId,
                () => posting.RecordInterview(applicationId, interviewId, passed, note, nowUtc));

        /// <summary>Kết quả đạt: trả ngày bắt đầu và thời gian làm việc.</summary>
        public static ServiceResult Offer(Company company, JobPosting posting, Guid actorUserId,
            Guid applicationId, DateTime startDateUtc, string workingSchedule, DateTime nowUtc) =>
            IfRecruiter(company, posting, actorUserId,
                () => posting.Offer(applicationId, startDateUtc, workingSchedule, nowUtc));

        public static ServiceResult Reject(Company company, JobPosting posting, Guid actorUserId,
            Guid applicationId, string reason) =>
            IfRecruiter(company, posting, actorUserId, () => posting.Reject(applicationId, reason));

        /// <summary>Hợp đồng lao động đã hiệu lực: đánh dấu đã tuyển và thêm vào công ty.</summary>
        public static ServiceResult CompleteHiring(Company company, JobPosting posting, Guid actorUserId,
            LaborContract contract, CompanyType memberType) =>
            IfRecruiter(company, posting, actorUserId, () =>
            {
                if (contract is null || contract.Progress != ContractStatus.Active ||
                    contract.CompanyId != company.Id || contract.ApplicationId is not { } applicationId)
                    return ServiceResult.Failure("Cần hợp đồng lao động đang hiệu lực của hồ sơ này.");

                var application = posting.FindApplication(applicationId);
                if (application is null || application.UserId != contract.UserId ||
                    application.Progress != ApplicationStatus.OfferAccepted)
                    return ServiceResult.Conflict("Hồ sơ chưa ở trạng thái nhận việc.");

                if (!company.IsWorkingMember(contract.UserId))
                {
                    var added = company.AddMember(actorUserId, contract.UserId, memberType);
                    if (!added.IsSuccess) return added;
                }
                application.MarkHired();
                return ServiceResult.Success("Hoàn tất tuyển dụng.");
            });
    }
    #endregion

    #region job posting
    /// <summary>Tin tuyển dụng, là gốc quản lý hồ sơ ứng tuyển.</summary>
    public class JobPosting : EntityBase
    {
        public Guid CompanyId { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public EmploymentType EmploymentType { get; private set; }
        public int Openings { get; private set; }
        public DateTime ClosesAtUtc { get; private set; }
        public JobPostingStatus Progress { get; private set; }

        private readonly List<JobApplication> _applications = new();
        public IReadOnlyCollection<JobApplication> Applications => _applications.AsReadOnly();

        private JobPosting() { }

        internal static ServiceResult<JobPosting> Create(Guid companyId, string title, string description,
            EmploymentType type, int openings, DateTime closesAtUtc)
        {
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(description))
                return ServiceResult<JobPosting>.Failure("Tiêu đề và mô tả không được để trống.");
            if (!Enum.IsDefined(type) || openings <= 0)
                return ServiceResult<JobPosting>.Failure("Loại hình hoặc số lượng tuyển không hợp lệ.");
            if (closesAtUtc <= DateTime.UtcNow)
                return ServiceResult<JobPosting>.Failure("Hạn nộp phải ở tương lai.");

            return ServiceResult<JobPosting>.Success(new JobPosting
            {
                CompanyId = companyId,
                Title = title.Trim(),
                Description = description.Trim(),
                EmploymentType = type,
                Openings = openings,
                ClosesAtUtc = closesAtUtc
            });
        }

        internal ServiceResult Publish() => Move(Progress == JobPostingStatus.Draft, JobPostingStatus.Open);
        internal ServiceResult Close() => Move(Progress == JobPostingStatus.Open, JobPostingStatus.Closed);
        internal ServiceResult Cancel() => Move(
            Progress is JobPostingStatus.Draft or JobPostingStatus.Open, JobPostingStatus.Cancelled);

        #region thao tác của ứng viên
        public ServiceResult<JobApplication> Apply(User candidate, string? cvFileId, DateTime nowUtc)
        {
            if (candidate is null || candidate.Status != EntityStatus.Active)
                return ServiceResult<JobApplication>.Forbidden("Tài khoản không hoạt động.");
            if (Progress != JobPostingStatus.Open || nowUtc > ClosesAtUtc)
                return ServiceResult<JobApplication>.Failure("Tin không còn nhận hồ sơ.");
            if (_applications.Any(a => a.UserId == candidate.Id && a.Progress != ApplicationStatus.Withdrawn))
                return ServiceResult<JobApplication>.Failure("Bạn đã ứng tuyển vị trí này.");

            var application = JobApplication.Create(Id, candidate.Id, cvFileId, nowUtc);
            _applications.Add(application);
            MarkUpdated();
            return ServiceResult<JobApplication>.Success(application);
        }

        /// <param name="busy">Các lịch đã xác nhận của ứng viên và người phỏng vấn.</param>
        public ServiceResult ConfirmInterview(Guid candidateUserId, Guid applicationId, Guid interviewId,
            DateTime slotUtc, IEnumerable<Interview> busy, DateTime nowUtc) =>
            AsCandidate(candidateUserId, applicationId,
                a => a.FindInterview(interviewId)?.Confirm(slotUtc, busy, nowUtc) ?? InterviewNotFound());

        public ServiceResult DeclineInterview(Guid candidateUserId, Guid applicationId, Guid interviewId,
            string? reason) =>
            AsCandidate(candidateUserId, applicationId,
                a => a.FindInterview(interviewId)?.Decline(reason) ?? InterviewNotFound());

        public ServiceResult RespondToOffer(Guid candidateUserId, Guid applicationId, bool accept) =>
            AsCandidate(candidateUserId, applicationId, a =>
            {
                if (accept && _applications.Count(x => x.Progress is ApplicationStatus.OfferAccepted
                        or ApplicationStatus.Hired) >= Openings)
                    return ServiceResult.Conflict("Vị trí đã đủ người.");
                return a.Respond(accept);
            });

        public ServiceResult Withdraw(Guid candidateUserId, Guid applicationId) =>
            AsCandidate(candidateUserId, applicationId, a => a.Withdraw());
        #endregion

        #region thao tác của công ty (gọi qua Recruitment)
        internal ServiceResult Invite(Guid applicationId, Guid interviewerUserId, InterviewMode mode,
            string location, IReadOnlyCollection<DateTime> slotsUtc, int durationMinutes, DateTime nowUtc) =>
            OnApplication(applicationId,
                a => a.Invite(interviewerUserId, mode, location, slotsUtc, durationMinutes, nowUtc));

        internal ServiceResult CancelInterview(Guid applicationId, Guid interviewId) =>
            OnApplication(applicationId, a => a.FindInterview(interviewId)?.Cancel() ?? InterviewNotFound());

        internal ServiceResult RecordInterview(Guid applicationId, Guid interviewId, bool passed,
            string? note, DateTime nowUtc) =>
            OnApplication(applicationId,
                a => a.FindInterview(interviewId)?.Complete(passed, note, nowUtc) ?? InterviewNotFound());

        internal ServiceResult Offer(Guid applicationId, DateTime startDateUtc, string schedule, DateTime nowUtc) =>
            OnApplication(applicationId, a => a.Offer(startDateUtc, schedule, nowUtc));

        internal ServiceResult Reject(Guid applicationId, string reason) =>
            OnApplication(applicationId, a => a.Reject(reason));
        #endregion

        internal JobApplication? FindApplication(Guid applicationId) =>
            _applications.FirstOrDefault(a => a.Id == applicationId);

        private ServiceResult OnApplication(Guid applicationId, Func<JobApplication, ServiceResult> action)
        {
            if (Progress is JobPostingStatus.Draft or JobPostingStatus.Cancelled)
                return ServiceResult.Conflict("Tin tuyển dụng không còn xử lý hồ sơ.");
            var application = FindApplication(applicationId);
            return application is null ? ServiceResult.NotFound("Không tìm thấy hồ sơ.") : action(application);
        }

        private ServiceResult AsCandidate(Guid userId, Guid applicationId,
            Func<JobApplication, ServiceResult> action) =>
            FindApplication(applicationId)?.UserId == userId
                ? OnApplication(applicationId, action)
                : ServiceResult.Forbidden("Bạn không có quyền với hồ sơ này.");

        private static ServiceResult InterviewNotFound() => ServiceResult.NotFound("Không tìm thấy lịch phỏng vấn.");

        private ServiceResult Move(bool allowed, JobPostingStatus to)
        {
            if (!allowed) return ServiceResult.Conflict("Trạng thái tin tuyển dụng không phù hợp.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
    #endregion

    #region job application
    public class JobApplication : EntityBase
    {
        public Guid JobPostingId { get; private set; }
        public Guid UserId { get; private set; }
        public string? CvFileId { get; private set; }
        public DateTime AppliedAtUtc { get; private set; }
        public ApplicationStatus Progress { get; private set; }
        public DateTime? StartDateUtc { get; private set; }
        public string? WorkingSchedule { get; private set; }
        public string? RejectReason { get; private set; }

        private readonly List<Interview> _interviews = new();
        public IReadOnlyCollection<Interview> Interviews => _interviews.AsReadOnly();

        private bool IsInProcess =>
            Progress is ApplicationStatus.Submitted or ApplicationStatus.Interviewing;

        private bool HasOpenInterview =>
            _interviews.Any(i => i.Progress is InterviewStatus.Invited or InterviewStatus.Confirmed);

        private JobApplication() { }

        internal static JobApplication Create(Guid postingId, Guid userId, string? cvFileId, DateTime nowUtc) =>
            new() { JobPostingId = postingId, UserId = userId, CvFileId = cvFileId, AppliedAtUtc = nowUtc };

        internal Interview? FindInterview(Guid interviewId) => _interviews.FirstOrDefault(i => i.Id == interviewId);

        internal ServiceResult Invite(Guid interviewerUserId, InterviewMode mode, string location,
            IReadOnlyCollection<DateTime> slotsUtc, int durationMinutes, DateTime nowUtc)
        {
            if (!IsInProcess || HasOpenInterview)
                return ServiceResult.Conflict("Hồ sơ đã kết thúc hoặc còn lịch phỏng vấn chưa xong.");
            var created = Interview.Create(Id, UserId, interviewerUserId, mode, location, slotsUtc,
                durationMinutes, nowUtc);
            if (!created.IsSuccess) return ServiceResult.Failure(created.Message);
            _interviews.Add(created.Data!);
            return Set(ApplicationStatus.Interviewing);
        }

        internal ServiceResult Offer(DateTime startDateUtc, string schedule, DateTime nowUtc)
        {
            var last = _interviews.Where(i => i.Progress == InterviewStatus.Completed)
                .MaxBy(i => i.ScheduledAtUtc);
            if (!IsInProcess || HasOpenInterview || last?.Passed != true)
                return ServiceResult.Conflict("Cần đạt vòng phỏng vấn gần nhất.");
            if (startDateUtc <= nowUtc || string.IsNullOrWhiteSpace(schedule))
                return ServiceResult.Failure("Ngày bắt đầu hoặc thời gian làm việc không hợp lệ.");
            StartDateUtc = startDateUtc;
            WorkingSchedule = schedule.Trim();
            return Set(ApplicationStatus.Offered);
        }

        internal ServiceResult Respond(bool accept) =>
            Progress != ApplicationStatus.Offered
                ? ServiceResult.Conflict("Không có lời mời nhận việc đang chờ.")
                : Set(accept ? ApplicationStatus.OfferAccepted : ApplicationStatus.OfferDeclined);

        internal ServiceResult Reject(string reason)
        {
            if (!IsInProcess) return ServiceResult.Conflict("Không từ chối được ở trạng thái này.");
            if (string.IsNullOrWhiteSpace(reason)) return ServiceResult.Failure("Phải nêu lý do.");
            CancelOpenInterviews();
            RejectReason = reason.Trim();
            return Set(ApplicationStatus.Failed);
        }

        internal ServiceResult Withdraw()
        {
            if (!IsInProcess && Progress != ApplicationStatus.Offered)
                return ServiceResult.Conflict("Không rút được hồ sơ ở trạng thái này.");
            CancelOpenInterviews();
            return Set(ApplicationStatus.Withdrawn);
        }

        internal void MarkHired() => Set(ApplicationStatus.Hired);

        private void CancelOpenInterviews()
        {
            foreach (var interview in _interviews.Where(i =>
                         i.Progress is InterviewStatus.Invited or InterviewStatus.Confirmed))
                interview.Cancel();
        }

        private ServiceResult Set(ApplicationStatus status)
        {
            Progress = status;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
    #endregion

    #region interview
    /// <summary>Một vòng phỏng vấn: công ty đề xuất khung giờ, ứng viên chọn một.</summary>
    public class Interview : EntityBase
    {
        public Guid ApplicationId { get; private set; }
        public Guid CandidateUserId { get; private set; }
        public Guid InterviewerUserId { get; private set; }
        public InterviewMode Mode { get; private set; }
        /// <summary>Đường dẫn họp trực tuyến hoặc địa chỉ.</summary>
        public string Location { get; private set; } = string.Empty;
        public int DurationMinutes { get; private set; }
        public DateTime? ScheduledAtUtc { get; private set; }
        public InterviewStatus Progress { get; private set; }
        public bool? Passed { get; private set; }
        public string? Note { get; private set; }

        private readonly List<InterviewSlot> _slots = new();
        public IReadOnlyCollection<InterviewSlot> Slots => _slots.AsReadOnly();

        private Interview() { }

        internal static ServiceResult<Interview> Create(Guid applicationId, Guid candidateUserId,
            Guid interviewerUserId, InterviewMode mode, string location,
            IReadOnlyCollection<DateTime> slotsUtc, int durationMinutes, DateTime nowUtc)
        {
            if (!Enum.IsDefined(mode) || string.IsNullOrWhiteSpace(location))
                return ServiceResult<Interview>.Failure("Hình thức hoặc địa điểm không hợp lệ.");
            if (durationMinutes <= 0 || slotsUtc is null || slotsUtc.Count == 0 || slotsUtc.Any(s => s <= nowUtc))
                return ServiceResult<Interview>.Failure("Khung giờ phỏng vấn phải ở tương lai.");
            if (candidateUserId == interviewerUserId)
                return ServiceResult<Interview>.Failure("Không thể tự phỏng vấn.");

            var interview = new Interview
            {
                ApplicationId = applicationId,
                CandidateUserId = candidateUserId,
                InterviewerUserId = interviewerUserId,
                Mode = mode,
                Location = location.Trim(),
                DurationMinutes = durationMinutes
            };
            interview._slots.AddRange(slotsUtc.Distinct().Select(s => InterviewSlot.Create(interview.Id, s)));
            return ServiceResult<Interview>.Success(interview);
        }

        internal ServiceResult Confirm(DateTime slotUtc, IEnumerable<Interview> busy, DateTime nowUtc)
        {
            if (Progress != InterviewStatus.Invited)
                return ServiceResult.Conflict("Lịch không còn chờ xác nhận.");
            if (slotUtc <= nowUtc || _slots.All(s => s.StartsAtUtc != slotUtc))
                return ServiceResult.Failure("Khung giờ không hợp lệ hoặc đã qua.");

            var end = slotUtc.AddMinutes(DurationMinutes);
            var overlaps = (busy ?? Enumerable.Empty<Interview>()).Any(o =>
                o.Id != Id && o.Progress == InterviewStatus.Confirmed && o.ScheduledAtUtc is { } start &&
                (o.CandidateUserId == CandidateUserId || o.InterviewerUserId == InterviewerUserId) &&
                slotUtc < start.AddMinutes(o.DurationMinutes) && start < end);
            if (overlaps) return ServiceResult.Conflict("Khung giờ bị trùng lịch.");

            ScheduledAtUtc = slotUtc;
            return Set(InterviewStatus.Confirmed);
        }

        internal ServiceResult Decline(string? reason)
        {
            if (Progress != InterviewStatus.Invited)
                return ServiceResult.Conflict("Lịch không còn chờ xác nhận.");
            Note = reason?.Trim();
            return Set(InterviewStatus.Declined);
        }

        internal ServiceResult Cancel() =>
            Progress is InterviewStatus.Invited or InterviewStatus.Confirmed
                ? Set(InterviewStatus.Cancelled)
                : ServiceResult.Conflict("Không hủy được lịch này.");

        internal ServiceResult Complete(bool passed, string? note, DateTime nowUtc)
        {
            if (Progress != InterviewStatus.Confirmed || ScheduledAtUtc > nowUtc)
                return ServiceResult.Conflict("Chỉ ghi kết quả cho buổi đã xác nhận và đã diễn ra.");
            Passed = passed;
            Note = note?.Trim();
            return Set(InterviewStatus.Completed);
        }

        private ServiceResult Set(InterviewStatus status)
        {
            Progress = status;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }

    public class InterviewSlot : EntityBase
    {
        public Guid InterviewId { get; private set; }
        public DateTime StartsAtUtc { get; private set; }

        private InterviewSlot() { }

        internal static InterviewSlot Create(Guid interviewId, DateTime startsAtUtc) =>
            new() { InterviewId = interviewId, StartsAtUtc = startsAtUtc };
    }
    #endregion
}