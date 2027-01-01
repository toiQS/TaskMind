using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ChatGroups;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities;

public partial class Company : EntityBase
{
        #region phòng ban, phân quyền và hội thoại công ty
        private readonly List<CompanyDepartment> _departments = new();
        public IReadOnlyCollection<CompanyDepartment> Departments => _departments.AsReadOnly();

        private readonly List<Chat> _chats = new();
        public IReadOnlyCollection<Chat> Chats => _chats.AsReadOnly();

        #region quyền theo vị trí
        private CompanyDepartmentMember? Placement(Guid companyMemberId) =>
            _departments.SelectMany(d => d.Members)
                .FirstOrDefault(m => m.CompanyMemberId == companyMemberId && m.Status == EntityStatus.Active);

        private bool IsInDepartment(Guid companyMemberId, DepartmentType type) =>
            _departments.Any(d => d.Type == type && d.Members.Any(m =>
                m.CompanyMemberId == companyMemberId && m.Status == EntityStatus.Active));

        private bool Holds(Guid userId, params Enum[] positions)
        {
            if (!IsOperational || FindMember(userId) is not { } member || Placement(member.Id) is not { } placement)
                return false;
            var department = _departments.First(d => d.Members.Contains(placement));
            return positions.Any(p => DepartmentPositions.DepartmentOf(p) == department.Type &&
                Convert.ToInt32(p) == placement.PositionCode);
        }

        internal bool HasDepartment(DepartmentType type) => _departments.Any(d => d.Type == type);

        private bool IsHrHead(Guid userId) => Holds(userId, HRPosition.Manager);

        internal bool CanManageHr(Guid userId) => IsOwner(userId) ||
            Holds(userId, HRPosition.Manager, HRPosition.DeputyManager, HRPosition.HRBusinessPartner);

        internal bool CanRecruit(Guid userId) =>
            CanManageHr(userId) || Holds(userId, HRPosition.RecruitmentSpecialist);

        /// <summary>Cho tầng Application hỏi quyền tuyển dụng. Cần load Members và Departments.</summary>
        public bool CanUserRecruit(Guid userId) => CanRecruit(userId);

        public bool IsActiveMember(Guid userId) =>
            IsOperational && FindMember(userId) is not null;

        public bool CanUserReviewStaffSkills(Guid userId) => CanManageHr(userId);

        public bool CanUserReviewStaffSkill(Guid userId, Guid staffUserId) =>
            CanManageHr(userId) && IsActiveStaffMember(staffUserId);

        public bool IsActiveStaffMember(Guid userId) =>
            IsOperational && FindMember(userId)?.Type == CompanyType.Staff;

        public bool CanUserTrain(Guid userId) => CanTrain(userId);

        public bool CanUserApproveTraining(Guid userId) => CanApproveTraining(userId);

        public ServiceResult<int> ReserveTrainingProgramSequence(Guid userId)
        {
            if (!CanApproveTraining(userId))
                return ServiceResult<int>.Forbidden("Bạn không có quyền duyệt chương trình đào tạo.");
            if (TrainingProgramSequence == int.MaxValue)
                return ServiceResult<int>.Failure("Đã đạt giới hạn số chương trình đào tạo.");
            TrainingProgramSequence++;
            MarkUpdated();
            return ServiceResult<int>.Success(TrainingProgramSequence);
        }

        public bool CanManageFinancials(Guid userId) =>
            IsOwner(userId) || Holds(userId,
                AccountingPosition.Manager,
                AccountingPosition.DeputyManager,
                AccountingPosition.ChiefAccountant,
                AccountingPosition.GeneralAccountant,
                AccountingPosition.Treasurer,
                AccountingPosition.FinancialAnalyst);

        public bool CanUserManageContracts(Guid userId) => IsOwner(userId);

        public bool CanUserManageAppointments(Guid userId) =>
            CanManageHr(userId) || CanManageProjects(userId);

        public bool CanUserManageCompanyInformation(Guid userId) => CanManageHr(userId);

        public ServiceResult UpdateInformation(Guid actorUserId, string name, string email, string phone, Address address)
        {
            if (!CanManageHr(actorUserId)) return ServiceResult.Forbidden(Denied);
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(phone) || address is null)
                return ServiceResult.Failure("Tên, email, số điện thoại và địa chỉ không được để trống.");
            CompanyName = name.Trim();
            Email = email.Trim();
            Phone = phone.Trim();
            Address = address;
            MarkUpdated();
            return ServiceResult.Success("Đã cập nhật thông tin công ty.");
        }

        internal bool CanDraftLaborContract(Guid userId) =>
            CanManageHr(userId) || Holds(userId, HRPosition.CompensationBenefits);

        internal bool CanTrain(Guid userId) =>
            Holds(userId, HRPosition.LearningDevelopment, ITPosition.Manager, ITPosition.TechnicalLeader);

        internal bool CanApproveTraining(Guid userId) =>
            IsOwner(userId) || Holds(userId, HRPosition.Manager, HRPosition.DeputyManager);

        internal bool CanManageProjects(Guid userId) => IsOwner(userId) ||
            Holds(userId, ITPosition.Manager, ITPosition.DeputyManager, ITPosition.ProjectManager);

        /// <summary>Nhân sự HR hoặc cấp quản lý chỉ Owner/Trưởng phòng HR được đụng tới; quản lý HR chỉ Owner.</summary>
        private bool CanTouch(Guid actorId, DepartmentType type, int code)
        {
            var isManagement = code >= DepartmentPositions.ManagementCode;
            if (type == DepartmentType.HumanResources && isManagement) return IsOwner(actorId);
            if (type == DepartmentType.HumanResources || isManagement) return IsOwner(actorId) || IsHrHead(actorId);
            return CanManageHr(actorId);
        }

        private bool CanManage(Guid actorId, CompanyMember target)
        {
            if (target.Type == CompanyType.Owner) return false;
            if (Placement(target.Id) is not { } placement) return CanManageHr(actorId);
            var department = _departments.First(d => d.Members.Contains(placement));
            return CanTouch(actorId, department.Type, placement.PositionCode);
        }
        #endregion

        #region phòng ban
        public ServiceResult<CompanyDepartment> CreateDepartment(Guid actorUserId, DepartmentType type,
            string? name = null)
        {
            if (!CanManageHr(actorUserId)) return ServiceResult<CompanyDepartment>.Forbidden(Denied);
            if (type == DepartmentType.None || !Enum.IsDefined(type))
                return ServiceResult<CompanyDepartment>.Failure("Loại phòng ban không hợp lệ.");
            if (HasDepartment(type)) return ServiceResult<CompanyDepartment>.Conflict("Phòng ban đã tồn tại.");

            var department = CompanyDepartment.Create(Id, type,
                string.IsNullOrWhiteSpace(name) ? type.ToString() : name.Trim());
            _departments.Add(department);
            MarkUpdated();
            SyncChats();
            return ServiceResult<CompanyDepartment>.Success(department);
        }

        /// <summary>Xếp vị trí hoặc điều chuyển; mỗi người chỉ thuộc một phòng ban.</summary>
        public ServiceResult AssignPosition(Guid actorUserId, Guid userId, Enum position)
        {
            if (DepartmentPositions.DepartmentOf(position) is not { } type)
                return ServiceResult.Failure("Vị trí không hợp lệ.");
            var member = FindMember(userId);
            var department = _departments.FirstOrDefault(d => d.Type == type);
            if (member is null || department is null)
                return ServiceResult.NotFound("Không tìm thấy thành viên hoặc phòng ban.");
            var code = Convert.ToInt32(position);
            if (!CanTouch(actorUserId, type, code) || (actorUserId == userId && !IsOwner(actorUserId)) ||
                (member.Type != CompanyType.Owner && !CanManage(actorUserId, member)))
                return ServiceResult.Forbidden(Denied);
            if (member.Type == CompanyType.Seconded ||
                (member.IsIntern && code >= DepartmentPositions.ManagementCode))
                return ServiceResult.Failure("Nhân sự mượn hoặc thực tập sinh không được giữ vị trí này.");
            if (type != DepartmentType.InformationTechnology && HasOpenProject(member))
                return ServiceResult.Conflict("Cần rời các dự án trước khi chuyển khỏi phòng Kỹ thuật.");

            LeaveAllDepartments(member.Id);
            department.Add(member.Id, code);
            MarkUpdated();
            SyncChats();
            return ServiceResult.Success();
        }

        public ServiceResult RemoveFromDepartment(Guid actorUserId, Guid userId)
        {
            var member = FindMember(userId);
            if (member is null || Placement(member.Id) is null) return ServiceResult.NotFound();
            var allowed = member.Type == CompanyType.Owner ? IsOwner(actorUserId) : CanManage(actorUserId, member);
            if (!allowed) return ServiceResult.Forbidden(Denied);
            if (member.Type != CompanyType.Owner && HasOpenProject(member))
                return ServiceResult.Conflict("Cần rời các dự án trước.");

            LeaveAllDepartments(member.Id);
            MarkUpdated();
            SyncChats();
            return ServiceResult.Success();
        }

        private bool HasOpenProject(CompanyMember member) =>
            _projects.Any(p => !p.IsTraining && !IsClosed(p.Project) &&
                p.Members.Any(m => m.IsActive && m.CompanyMemberId == member.Id));

        private void LeaveAllDepartments(Guid companyMemberId)
        {
            foreach (var department in _departments) department.Remove(companyMemberId);
        }
        #endregion

        #region hội thoại
        private ServiceResult Synced(ServiceResult result)
        {
            if (result.IsSuccess) SyncChats();
            return result;
        }

        /// <summary>
        /// Đồng bộ mọi hội thoại theo nhân sự hiện tại. Cần load Members, Departments, Projects (kèm Members)
        /// và Chats (kèm Members) trước khi thao tác.
        /// </summary>
        internal void SyncChats()
        {
            var active = _members.Where(m => m.Status == EntityStatus.Active).ToDictionary(m => m.Id, m => m.UserId);
            IEnumerable<Guid> Users(IEnumerable<Guid> memberIds) =>
                memberIds.Where(active.ContainsKey).Select(id => active[id]);

            var managers = _departments.SelectMany(d => d.Members)
                .Where(m => m.Status == EntityStatus.Active && m.PositionCode >= DepartmentPositions.ManagementCode)
                .Select(m => m.CompanyMemberId);
            var owners = _members.Where(m => m.Type == CompanyType.Owner && m.Status == EntityStatus.Active)
                .Select(m => m.Id);
            Ensure(ChatKind.Leadership, Id, $"Lãnh đạo - {CompanyName}", Users(owners.Concat(managers)));

            foreach (var d in _departments)
                Ensure(ChatKind.Department, d.Id, d.Name,
                    Users(d.Members.Where(m => m.Status == EntityStatus.Active).Select(m => m.CompanyMemberId)));

            foreach (var p in _projects)
                Ensure(ChatKind.Project, p.Id, p.Project.Title,
                    Users(p.Members.Where(m => m.IsActive).Select(m => m.CompanyMemberId)));

            // Dự án đã chuyển sang công ty khác: giữ lịch sử, không còn thành viên
            foreach (var chat in _chats.Where(c => c.Kind == ChatKind.Project &&
                         _projects.All(p => p.Id != c.ScopeId)))
                chat.SyncMembers(Array.Empty<Guid>());

            foreach (var chat in _chats.Where(c => c.Kind == ChatKind.Recruitment))
                chat.SyncMembers(RecruiterIds().Append(chat.ScopeId));
        }

        private IEnumerable<Guid> RecruiterIds() =>
            _members.Where(m => m.Status == EntityStatus.Active && CanRecruit(m.UserId)).Select(m => m.UserId);

        private void Ensure(ChatKind kind, Guid scopeId, string name, IEnumerable<Guid> accountIds)
        {
            var chat = _chats.FirstOrDefault(c => c.Kind == kind && c.ScopeId == scopeId);
            if (chat is null)
            {
                chat = Chat.Create(kind, scopeId, name, companyId: Id);
                _chats.Add(chat);
            }
            chat.SyncMembers(accountIds);
        }

        /// <summary>Ứng viên hoặc bộ phận tuyển dụng mở hội thoại; đã có thì dùng lại.</summary>
        public ServiceResult<Chat> OpenRecruitmentChat(Guid actorUserId, Guid candidateUserId)
        {
            if (!IsOperational || candidateUserId == Guid.Empty ||
                (actorUserId != candidateUserId && !CanRecruit(actorUserId)) ||
                FindMember(candidateUserId) is not null)
                return ServiceResult<Chat>.Forbidden(Denied);
            Ensure(ChatKind.Recruitment, candidateUserId, $"Tuyển dụng - {CompanyName}",
                RecruiterIds().Append(candidateUserId));
            return ServiceResult<Chat>.Success(
                _chats.First(c => c.Kind == ChatKind.Recruitment && c.ScopeId == candidateUserId));
        }
        #endregion
        #endregion
    
}
