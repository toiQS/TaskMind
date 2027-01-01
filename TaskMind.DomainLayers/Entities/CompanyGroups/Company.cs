using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities;

public partial class Company : EntityBase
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
        public int TrainingProgramSequence { get; private set; }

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
            var result = UpdateStatus(EntityStatus.Active);
            if (result.IsSuccess) SyncChats(); // khởi tạo hội thoại lãnh đạo
            return result;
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
        public ServiceResult AddMember(Guid actorUserId, Guid userId, bool isIntern = false)
        {
            if (!CanManageHr(actorUserId)) return ServiceResult.Forbidden(Denied);
            return AddMemberCore(userId, isIntern, out _);
        }

        internal ServiceResult CompleteRecruitmentHire(Guid actorUserId, Guid userId, bool isIntern,
            DepartmentType? departmentType, int? positionCode)
        {
            if (!CanRecruit(actorUserId)) return ServiceResult.Forbidden(Denied);
            if (userId == Guid.Empty) return ServiceResult.Failure("Người dùng không hợp lệ.");
            if (departmentType.HasValue != positionCode.HasValue)
                return ServiceResult.Failure("Phòng ban và vị trí tuyển dụng không khớp.");

            var existing = _members.FirstOrDefault(m => m.UserId == userId);
            if (existing?.Status == EntityStatus.Deleted)
                return ServiceResult.Conflict("Không thể tuyển lại thành viên đã bị xóa khỏi công ty.");

            var activeMember = existing is { Status: EntityStatus.Active } ? existing : null;
            var memberType = activeMember?.Type ?? CompanyType.Staff;
            var memberIsIntern = activeMember?.IsIntern ?? isIntern;
            CompanyDepartment? department = null;
            var code = 0;

            if (departmentType is { } type && positionCode is { } requestedCode)
            {
                if (!Enum.IsDefined(type) || type == DepartmentType.None)
                    return ServiceResult.Failure("Phòng ban tuyển dụng không hợp lệ.");

                var position = DepartmentPositions.ToPosition(type, requestedCode);
                if (DepartmentPositions.DepartmentOf(position) != type)
                    return ServiceResult.Failure("Vị trí tuyển dụng không hợp lệ.");

                department = _departments.FirstOrDefault(d => d.Type == type);
                if (department is null)
                    return ServiceResult.NotFound("Không tìm thấy phòng ban tuyển dụng.");

                code = requestedCode;
                if (memberType == CompanyType.Seconded ||
                    (memberIsIntern && code >= DepartmentPositions.ManagementCode))
                    return ServiceResult.Failure("Nhân sự mượn hoặc thực tập sinh không được giữ vị trí này.");
                if ((type == DepartmentType.HumanResources || code >= DepartmentPositions.ManagementCode) &&
                    !CanTouch(actorUserId, type, code))
                    return ServiceResult.Forbidden(Denied);
                if (memberType == CompanyType.Owner && !CanManageHr(actorUserId))
                    return ServiceResult.Forbidden(Denied);
                if (type != DepartmentType.InformationTechnology && activeMember is not null &&
                    HasOpenProject(activeMember))
                    return ServiceResult.Conflict("Cần rời các dự án trước khi chuyển khỏi phòng Kỹ thuật.");
            }

            CompanyMember? member = activeMember;
            if (activeMember is null)
            {
                var added = AddMemberCore(userId, isIntern, out member);
                if (!added.IsSuccess) return added;
            }

            if (department is not null)
            {
                if (member is null)
                    throw new InvalidOperationException("Thành viên tuyển dụng không được khởi tạo.");
                LeaveAllDepartments(member.Id);
                department.Add(member.Id, code);
                MarkUpdated();
                SyncChats();
            }

            return ServiceResult.Success("Hoàn tất tuyển dụng.");
        }

        private ServiceResult AddMemberCore(Guid userId, bool isIntern, out CompanyMember? member)
        {
            member = null;
            if (userId == Guid.Empty) return ServiceResult.Failure("Người dùng không hợp lệ.");
            var existing = _members.FirstOrDefault(m => m.UserId == userId);
            if (existing is not null)
            {
                if (existing.Status == EntityStatus.Active) return ServiceResult.Conflict("Người này đã là thành viên.");
                var rejoined = existing.Rejoin(isIntern);
                if (!rejoined.IsSuccess) return rejoined;
                member = existing;
                MarkUpdated();
                SyncChats();
                return ServiceResult.Success();
            }
            var created = CompanyMember.AddMember(userId, Id, CompanyType.Staff);
            if (!created.IsSuccess || created.Data is null) return ServiceResult.Failure("Thông tin thành viên không hợp lệ.");
            if (isIntern) created.Data.MarkIntern();
            _members.Add(created.Data);
            member = created.Data;
            MarkUpdated();
            SyncChats();
            return ServiceResult.Success();
        }

        /// <summary>Giữ lại thực tập sinh thành nhân viên chính thức.</summary>
        public ServiceResult PromoteIntern(Guid actorUserId, Guid userId)
        {
            if (!CanManageHr(actorUserId)) return ServiceResult.Forbidden(Denied);
            var member = FindMember(userId);
            if (member is null) return ServiceResult.NotFound();
            if (!member.IsIntern) return ServiceResult.Conflict("Người này không phải thực tập sinh.");
            member.Promote();
            return ServiceResult.Success();
        }

        public ServiceResult RemoveMember(Guid actorUserId, Guid userId)
        {
            if (!CanManageHr(actorUserId)) return ServiceResult.Forbidden(Denied);
            var member = FindMember(userId);
            if (member is null) return ServiceResult.NotFound();
            return CanManage(actorUserId, member) ? Detach(member) : ServiceResult.Forbidden(Denied);
        }

        public ServiceResult AllowMemberLeave(Guid adminUserId, Guid userId)
        {
            if (!CanManageHr(adminUserId)) return ServiceResult.Forbidden(Denied);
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
            var ownsOpenProject = _projects.Any(p => !IsClosed(p.Project) &&
                p.Members.Any(m => m.IsActive && m.CompanyMemberId == member.Id && m.Role == ProjectRole.Owner));
            if (ownsOpenProject)
                return ServiceResult.Conflict("Cần chuyển quyền Owner trước.");
            foreach (var projectMember in _projects.SelectMany(p => p.Members)
                         .Where(m => m.IsActive && m.CompanyMemberId == member.Id))
                projectMember.Leave();
            LeaveAllDepartments(member.Id);
            var result = member.UpdateStatus(EntityStatus.Paused);
            MarkUpdated();
            SyncChats();
            return result;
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
            if (next.IsIntern || next.Type == CompanyType.Seconded)
                return ServiceResult.Failure("Không thể chuyển quyền sở hữu cho thực tập sinh.");
            var current = _members.FirstOrDefault(m => m.Type == CompanyType.Owner && m.Status == EntityStatus.Active);
            current?.ChangeType(CompanyType.Staff);
            next.ChangeType(CompanyType.Owner);
            _ownershipHistory.Add(new OwnershipTransfer(Id, current?.UserId, next.UserId, forcedByUserId, reason));
            ClearPendingTransfer();
            SyncChats();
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
            var result = UpdateStatus(EntityStatus.Deleted);
            SyncChats();
            return result;
        }
        #endregion


}
