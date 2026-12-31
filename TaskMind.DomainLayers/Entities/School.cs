using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities
{
    #region school
    /// <summary>Nhà trường. Mọi thao tác đều đi qua đây để kiểm tra quyền.</summary>
    public class School : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        public string SchoolName { get; private set; } = string.Empty;
        public string Field { get; private set; } = string.Empty;
        public Address Address { get; private set; } = null!;
        public string Email { get; private set; } = string.Empty;
        public string Phone { get; private set; } = string.Empty;
        public DateTime JoinDate { get; private set; }
        public bool IsVerified { get; private set; }

        private readonly List<SchoolMember> _members = new();
        public IReadOnlyCollection<SchoolMember> Members => _members.AsReadOnly();

        private readonly List<SchoolDepartment> _departments = new();
        public IReadOnlyCollection<SchoolDepartment> Departments => _departments.AsReadOnly();

        private School() : base(EntityStatus.Pending) { }

        public static ServiceResult<School> Register(string name, string field, Address address,
            string email, string phone, Guid adminUserId)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || address is null)
                return ServiceResult<School>.Failure("Thiếu tên, email hoặc địa chỉ.");
            if (adminUserId == Guid.Empty)
                return ServiceResult<School>.Failure("Người quản trị không hợp lệ.");

            var school = new School
            {
                SchoolName = name.Trim(),
                Field = field?.Trim() ?? string.Empty,
                Address = address,
                Email = email.Trim(),
                Phone = phone?.Trim() ?? string.Empty,
                JoinDate = DateTime.UtcNow
            };
            school._members.Add(SchoolMember.Create(school.Id, adminUserId, SchoolRole.Admin));
            return ServiceResult<School>.Success(school);
        }

        internal ServiceResult Verify()
        {
            if (IsVerified) return ServiceResult.Conflict("Trường đã được xác minh.");
            var result = UpdateStatus(EntityStatus.Active);
            if (result.IsSuccess)
            {
                IsVerified = true;
                SyncChats();
            }
            return result;
        }

        private bool IsOperational => IsVerified && Status == EntityStatus.Active;

        private SchoolMember? FindMember(Guid userId) =>
            _members.FirstOrDefault(m => m.UserId == userId && m.Status == EntityStatus.Active);

        private bool IsAdmin(Guid userId) => IsOperational && FindMember(userId)?.Role == SchoolRole.Admin;

        /// <summary>Người dùng là Admin của trường đang hoạt động.</summary>
        internal bool IsSchoolAdmin(Guid userId) => IsAdmin(userId);

        /// <summary>Người này đang cố vấn lớp hành chính có sinh viên đó.</summary>
        internal bool AdvisesStudent(Guid adviserUserId, Guid studentUserId)
        {
            var adviser = FindMember(adviserUserId);
            var student = FindMember(studentUserId);
            if (!IsOperational || adviser is null || student?.Role != SchoolRole.Student) return false;

            return _departments.Any(d => d.ClassManagements.Any(c =>
                d.Members.Any(dm => dm.Id == c.AdviserId && dm.SchoolMemberId == adviser.Id &&
                    dm.Status == EntityStatus.Active) &&
                c.Members.Any(m => m.SchoolMemberId == student.Id && m.Status == EntityStatus.Active)));
        }

        private SchoolDepartment? FindDepartment(Guid departmentId) =>
            _departments.FirstOrDefault(d => d.Id == departmentId);

        /// <summary>Admin trường, hoặc trưởng/phó của đúng khoa đó.</summary>
        private SchoolDepartment? ManagedDepartment(Guid userId, Guid departmentId)
        {
            var department = FindDepartment(departmentId);
            if (!IsOperational || department is null) return null;
            if (IsAdmin(userId)) return department;
            var member = FindMember(userId);
            return member is not null && department.Members.Any(m => m.SchoolMemberId == member.Id &&
                    m.Title is JobTitle.DepartmentManager or JobTitle.DeputyDepartmentManager)
                ? department : null;
        }

        #region thành viên
        public ServiceResult AddMember(Guid actorUserId, Guid userId, SchoolRole role)
        {
            if (!IsAdmin(actorUserId)) return ServiceResult.Forbidden(Denied);
            if (userId == Guid.Empty || role == SchoolRole.None || !Enum.IsDefined(role))
                return ServiceResult.Failure("Thành viên hoặc vai trò không hợp lệ.");
            if (FindMember(userId) is not null)
                return ServiceResult.Conflict("Người này đã thuộc trường.");

            _members.Add(SchoolMember.Create(Id, userId, role));
            MarkUpdated();
            SyncChats();
            return ServiceResult.Success();
        }

        public ServiceResult RemoveMember(Guid actorUserId, Guid userId)
        {
            if (!IsAdmin(actorUserId)) return ServiceResult.Forbidden(Denied);
            var member = FindMember(userId);
            if (member is null) return ServiceResult.NotFound("Không tìm thấy thành viên.");
            if (member.Role == SchoolRole.Admin &&
                _members.Count(m => m.Role == SchoolRole.Admin && m.Status == EntityStatus.Active) == 1)
                return ServiceResult.Conflict("Trường phải còn ít nhất một Admin.");
            if (_departments.SelectMany(d => d.Members).Any(dm => dm.SchoolMemberId == member.Id &&
                    _departments.Any(d => d.HasOpenWork(dm.Id))))
                return ServiceResult.Conflict("Cần bàn giao lớp đang phụ trách trước.");

            var result = member.UpdateStatus(EntityStatus.Deleted);
            MarkUpdated();
            SyncChats();
            return result;
        }
        #endregion

        #region bàn giao
        public ServiceResult ChangeAdviser(Guid actorUserId, Guid departmentId, Guid classId, Guid departmentMemberId)
        {
            var department = ManagedDepartment(actorUserId, departmentId);
            var cls = department?.FindClass(classId);
            var staff = department?.Members.FirstOrDefault(m => m.Id == departmentMemberId);
            if (cls is null || staff is null) return ServiceResult.Forbidden(Denied);
            cls.ChangeAdviser(staff);
            return ServiceResult.Success();
        }

        public ServiceResult ChangeLecturer(Guid actorUserId, Guid departmentId, Guid classRoomId, Guid departmentMemberId)
        {
            var department = ManagedDepartment(actorUserId, departmentId);
            var room = department?.FindClassRoom(classRoomId);
            var staff = department?.Members.FirstOrDefault(m => m.Id == departmentMemberId);
            if (room is null || room.IsFinished || staff is null) return ServiceResult.Forbidden(Denied);
            room.ChangeLecturer(staff);
            SyncChats();
            return ServiceResult.Success();
        }
        #endregion

        #region khoa / bộ môn
        public ServiceResult<SchoolDepartment> CreateDepartment(Guid actorUserId, string name, bool isInformationTechnology)
        {
            if (!IsAdmin(actorUserId)) return ServiceResult<SchoolDepartment>.Forbidden(Denied);
            if (string.IsNullOrWhiteSpace(name)) return ServiceResult<SchoolDepartment>.Failure("Tên khoa không được để trống.");
            if (_departments.Any(d => string.Equals(d.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)))
                return ServiceResult<SchoolDepartment>.Conflict("Khoa đã tồn tại.");

            var schoolDepartment = SchoolDepartment.Create(Id, name.Trim(), isInformationTechnology);
            _departments.Add(schoolDepartment);
            MarkUpdated();
            SyncChats();
            return ServiceResult<SchoolDepartment>.Success(schoolDepartment);
        }

        public ServiceResult AddDepartmentMember(Guid actorUserId, Guid departmentId, Guid userId, JobTitle title)
        {
            if (!IsAdmin(actorUserId)) return ServiceResult.Forbidden(Denied);
            var department = FindDepartment(departmentId);
            var member = FindMember(userId);
            if (department is null || member is null) return ServiceResult.NotFound("Không tìm thấy khoa hoặc thành viên.");
            if (member.Role == SchoolRole.Student) return ServiceResult.Failure("Sinh viên không thuộc nhân sự khoa.");
            var result = department.AddMember(member, title);
            if (result.IsSuccess) SyncChats();
            return result;
        }
        #endregion

        #region môn học, lớp hành chính, lớp học phần
        public ServiceResult<Subject> CreateSubject(Guid actorUserId, Guid departmentId, string name, string description,
            Skill skill, SkillLevel targetLevel)
        {
            var department = ManagedDepartment(actorUserId, departmentId);
            return department is null
                ? ServiceResult<Subject>.Forbidden(Denied)
                : department.CreateSubject(name, description, skill, targetLevel);
        }

        public ServiceResult SetSubjectOpen(Guid actorUserId, Guid departmentId, Guid subjectId, bool isOpen)
        {
            var subject = ManagedDepartment(actorUserId, departmentId)?.FindSubject(subjectId);
            return subject is null ? ServiceResult.Forbidden(Denied) : subject.SetOpen(isOpen);
        }

        /// <summary>Đặt môn bắt buộc phải đạt trước khi học một môn (có thể thuộc khoa khác).</summary>
        public ServiceResult AddPrerequisite(Guid actorUserId, Guid departmentId, Guid subjectId, Guid requiredSubjectId)
        {
            var subject = ManagedDepartment(actorUserId, departmentId)?.FindSubject(subjectId);
            if (subject is null) return ServiceResult.Forbidden(Denied);
            var required = FindSubject(requiredSubjectId);
            if (required is null) return ServiceResult.NotFound("Không tìm thấy môn bắt buộc trong trường.");
            if (required.Id == subject.Id || Requires(required, subject.Id))
                return ServiceResult.Conflict("Môn bắt buộc tạo thành vòng lặp.");
            var result = subject.AddPrerequisite(required);
            if (result.IsSuccess) MarkUpdated();
            return result;
        }

        public ServiceResult RemovePrerequisite(Guid actorUserId, Guid departmentId, Guid subjectId, Guid requiredSubjectId)
        {
            var subject = ManagedDepartment(actorUserId, departmentId)?.FindSubject(subjectId);
            return subject is null ? ServiceResult.Forbidden(Denied) : subject.RemovePrerequisite(requiredSubjectId);
        }

        public ServiceResult<ClassManagement> CreateClassManagement(Guid actorUserId, Guid departmentId,
            string name, int academicYear, Guid adviserDepartmentMemberId)
        {
            var department = ManagedDepartment(actorUserId, departmentId);
            return department is null
                ? ServiceResult<ClassManagement>.Forbidden(Denied)
                : department.CreateClass(name, academicYear, adviserDepartmentMemberId);
        }

        /// <summary>Trưởng khoa hoặc cố vấn của lớp thêm sinh viên; bảng điểm được tạo cùng lúc.</summary>
        public ServiceResult<ClassManagementMember> AddStudent(Guid actorUserId, Guid departmentId,
            Guid classId, Guid studentUserId)
        {
            var department = FindDepartment(departmentId);
            var cls = department?.FindClass(classId);
            if (!IsOperational || cls is null) return ServiceResult<ClassManagementMember>.NotFound("Không tìm thấy lớp.");
            if (ManagedDepartment(actorUserId, departmentId) is null && !IsMember(actorUserId, cls.DepartmentMember))
                return ServiceResult<ClassManagementMember>.Forbidden(Denied);

            var student = FindMember(studentUserId);
            if (student?.Role != SchoolRole.Student)
                return ServiceResult<ClassManagementMember>.Failure("Người này không phải sinh viên của trường.");
            if (_departments.SelectMany(d => d.ClassManagements).Any(c => c.Members.Any(m => m.SchoolMemberId == student.Id)))
                return ServiceResult<ClassManagementMember>.Conflict("Sinh viên đã có lớp hành chính.");

            return ServiceResult<ClassManagementMember>.Success(cls.Add(student));
        }

        public ServiceResult<ClassRoom> OpenClassRoom(Guid actorUserId, Guid departmentId, Guid subjectId,
            string nameRoom, Guid lecturerDepartmentMemberId, int projectWeight)
        {
            var department = ManagedDepartment(actorUserId, departmentId);
            return department is null
                ? ServiceResult<ClassRoom>.Forbidden(Denied)
                : department.OpenClassRoom(subjectId, nameRoom, lecturerDepartmentMemberId, projectWeight);
        }

        /// <summary>Ghi danh sinh viên vào lớp học phần. Môn CNTT thì tạo luôn dự án môn học.</summary>
        public ServiceResult EnrollStudent(Guid actorUserId, Guid departmentId, Guid classRoomId, Guid studentUserId)
        {
            var department = ManagedDepartment(actorUserId, departmentId);
            var room = department?.FindClassRoom(classRoomId);
            if (room is null) return ServiceResult.Forbidden(Denied);
            var student = FindClassStudent(studentUserId);
            if (student is null) return ServiceResult.NotFound("Sinh viên chưa có lớp hành chính.");
            var result = room.Enroll(student, department!.IsInformationTechnology);
            if (result.IsSuccess) SyncChats();
            return result;
        }
        #endregion

        #region tổng hợp từ lớp lên khoa rồi lên trường
        public PassSummary? ClassSummary(Guid actorUserId, Guid departmentId, Guid classId)
        {
            var cls = FindDepartment(departmentId)?.FindClass(classId);
            return cls is not null && (ManagedDepartment(actorUserId, departmentId) is not null ||
                    IsMember(actorUserId, cls.DepartmentMember))
                ? PassSummary.Of(new[] { cls }) : null;
        }

        public PassSummary? DepartmentSummary(Guid actorUserId, Guid departmentId) =>
            ManagedDepartment(actorUserId, departmentId) is { } department
                ? PassSummary.Of(department.ClassManagements) : null;

        public PassSummary? SchoolSummary(Guid actorUserId) =>
            IsAdmin(actorUserId) ? PassSummary.Of(_departments.SelectMany(d => d.ClassManagements)) : null;
        #endregion

        private Subject? FindSubject(Guid subjectId) =>
            _departments.SelectMany(d => d.Subjects).FirstOrDefault(s => s.Id == subjectId);

        /// <summary>Môn <paramref name="from"/> có yêu cầu (trực tiếp hoặc gián tiếp) môn đích không.</summary>
        private bool Requires(Subject from, Guid targetId)
        {
            var seen = new HashSet<Guid>();
            var pending = new Stack<Subject>();
            pending.Push(from);
            while (pending.Count > 0)
            {
                foreach (var item in pending.Pop().Prerequisites)
                {
                    if (item.RequiredSubjectId == targetId) return true;
                    if (seen.Add(item.RequiredSubjectId) && FindSubject(item.RequiredSubjectId) is { } next)
                        pending.Push(next);
                }
            }
            return false;
        }

        private bool IsMember(Guid userId, DepartmentMember departmentMember) =>
            IsOperational && FindMember(userId) is { } member && member.Id == departmentMember.SchoolMemberId;

        private ClassManagementMember? FindClassStudent(Guid userId) =>
            FindMember(userId) is { } member
                ? _departments.SelectMany(d => d.ClassManagements).SelectMany(c => c.Members)
                    .FirstOrDefault(m => m.SchoolMemberId == member.Id)
                : null;

        #region hội thoại nội bộ cơ sở đào tạo
        private readonly List<Chat> _chats = new();
        public IReadOnlyCollection<Chat> Chats => _chats.AsReadOnly();

        internal bool IsStaff(Guid userId) =>
            IsOperational && FindMember(userId) is { Role: not SchoolRole.Student };

        internal IEnumerable<Guid> AdminUserIds() => _members
            .Where(m => m.Role == SchoolRole.Admin && m.Status == EntityStatus.Active).Select(m => m.UserId);

        internal void SyncChats()
        {
            var active = _members.Where(m => m.Status == EntityStatus.Active).ToDictionary(m => m.Id, m => m.UserId);
            IEnumerable<Guid> Users(IEnumerable<DepartmentMember> staff) => staff
                .Where(m => m.Status == EntityStatus.Active && active.ContainsKey(m.SchoolMemberId))
                .Select(m => active[m.SchoolMemberId]);

            var heads = _departments.SelectMany(d => Users(d.Members.Where(m =>
                m.Title is JobTitle.DepartmentManager or JobTitle.DeputyDepartmentManager)));
            Ensure(ChatKind.Leadership, Id, $"Lãnh đạo - {SchoolName}", AdminUserIds().Concat(heads));

            foreach (var department in _departments)
            {
                Ensure(ChatKind.Department, department.Id, department.Name, Users(department.Members));

                // Dự án môn học: sinh viên và giảng viên phụ trách
                foreach (var room in department.ClassRooms)
                    foreach (var project in room.Projects)
                    {
                        var student = room.Students.FirstOrDefault(s =>
                            s.ClassManagementMemberId == project.ClassManagementMemberId);
                        if (student is null) continue;
                        var studentUserId = student.ClassManagementMember.SchoolMember.UserId;
                        Ensure(ChatKind.Project, project.Id, $"Dự án - {room.NameRoom}",
                            new[] { studentUserId, room.Lecturer.SchoolMember.UserId }
                                .Where(active.ContainsValue));
                    }
            }
        }

        private void Ensure(ChatKind kind, Guid scopeId, string name, IEnumerable<Guid> accountIds)
        {
            var chat = _chats.FirstOrDefault(c => c.Kind == kind && c.ScopeId == scopeId);
            if (chat is null)
            {
                chat = Chat.Create(kind, scopeId, name, schoolId: Id);
                _chats.Add(chat);
            }
            chat.SyncMembers(accountIds);
        }
        #endregion
    }
    #endregion

    public record PassSummary(int Total, int Passed)
    {
        public decimal Percent => Total == 0 ? 0 : Passed * 100m / Total;

        internal static PassSummary Of(IEnumerable<ClassManagement> classes)
        {
            var tables = classes.SelectMany(c => c.Members).SelectMany(m => m.Transcript.SubTables).ToList();
            return new(tables.Count, tables.Count(t => t.IsPassed));
        }
    }

    #region school member - thành viên nhà trường
    public class SchoolMember : EntityBase
    {
        public Guid UserId { get; private set; }
        [ForeignKey(nameof(UserId))]
        public User User { get; private set; } = null!;

        public Guid SchoolId { get; private set; }
        [ForeignKey(nameof(SchoolId))]
        public School School { get; private set; } = null!;

        public SchoolRole Role { get; private set; }

        private SchoolMember() { }

        internal static SchoolMember Create(Guid schoolId, Guid userId, SchoolRole role) =>
            new() { SchoolId = schoolId, UserId = userId, Role = role };
    }
    #endregion

    #region SchoolDepartment - khoa
    public class SchoolDepartment : EntityBase
    {
        public string Name { get; private set; } = string.Empty;
        /// <summary>Khoa thuộc ngành CNTT: mọi môn của khoa cần dự án môn học.</summary>
        public bool IsInformationTechnology { get; private set; }

        public Guid SchoolId { get; private set; }
        [ForeignKey(nameof(SchoolId))]
        public School School { get; private set; } = null!;

        private readonly List<DepartmentMember> _members = new();
        public IReadOnlyCollection<DepartmentMember> Members => _members.AsReadOnly();
        private readonly List<Subject> _subjects = new();
        public IReadOnlyCollection<Subject> Subjects => _subjects.AsReadOnly();
        private readonly List<ClassManagement> _classManagements = new();
        public IReadOnlyCollection<ClassManagement> ClassManagements => _classManagements.AsReadOnly();
        private readonly List<ClassRoom> _classRooms = new();
        public IReadOnlyCollection<ClassRoom> ClassRooms => _classRooms.AsReadOnly();

        private SchoolDepartment() { }

        internal static SchoolDepartment Create(Guid schoolId, string name, bool isInformationTechnology) =>
            new() { SchoolId = schoolId, Name = name, IsInformationTechnology = isInformationTechnology };

        internal Subject? FindSubject(Guid id) => _subjects.FirstOrDefault(s => s.Id == id);
        internal ClassManagement? FindClass(Guid id) => _classManagements.FirstOrDefault(c => c.Id == id);
        internal ClassRoom? FindClassRoom(Guid id) => _classRooms.FirstOrDefault(r => r.Id == id);
        private DepartmentMember? FindStaff(Guid id) => _members.FirstOrDefault(m => m.Id == id);

        internal bool HasOpenWork(Guid departmentMemberId) =>
            _classRooms.Any(r => !r.IsFinished && r.LecturerId == departmentMemberId) ||
            _classManagements.Any(c => c.AdviserId == departmentMemberId);

        internal ServiceResult AddMember(SchoolMember member, JobTitle title)
        {
            if (title == JobTitle.None || !Enum.IsDefined(title)) return ServiceResult.Failure("Chức danh không hợp lệ.");
            if (_members.Any(m => m.SchoolMemberId == member.Id)) return ServiceResult.Conflict("Đã thuộc khoa.");
            _members.Add(DepartmentMember.Create(Id, member, title));
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal ServiceResult<Subject> CreateSubject(string name, string description,
            Skill skill, SkillLevel targetLevel)
        {
            if (skill is null || !skill.IsApproved || skill.Status != EntityStatus.Active)
                return ServiceResult<Subject>.Failure("Môn học phải gắn với kỹ năng đã duyệt và còn hoạt động.");
            if (!Enum.IsDefined(targetLevel))
                return ServiceResult<Subject>.Failure("Cấp kỹ năng không hợp lệ.");
            if (string.IsNullOrWhiteSpace(name)) return ServiceResult<Subject>.Failure("Tên môn không được để trống.");
            if (_subjects.Any(s => string.Equals(s.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)))
                return ServiceResult<Subject>.Conflict("Môn đã tồn tại.");
            var subject = Subject.Create(Id, name.Trim(), description?.Trim() ?? string.Empty, skill, targetLevel);
            _subjects.Add(subject);
            MarkUpdated();
            return ServiceResult<Subject>.Success(subject);
        }

        internal ServiceResult<ClassManagement> CreateClass(string name, int academicYear, Guid adviserId)
        {
            var adviser = FindStaff(adviserId);
            if (string.IsNullOrWhiteSpace(name) || academicYear < 2000 || adviser is null)
                return ServiceResult<ClassManagement>.Failure("Tên lớp, niên khóa hoặc cố vấn không hợp lệ.");
            var cls = ClassManagement.Create(Id, name.Trim(), academicYear, adviser);
            _classManagements.Add(cls);
            MarkUpdated();
            return ServiceResult<ClassManagement>.Success(cls);
        }

        internal ServiceResult<ClassRoom> OpenClassRoom(Guid subjectId, string nameRoom, Guid lecturerId, int projectWeight)
        {
            var subject = FindSubject(subjectId);
            var lecturer = FindStaff(lecturerId);
            if (subject is not { IsOpen: true }) return ServiceResult<ClassRoom>.Failure("Môn chưa mở.");
            if (lecturer is null || string.IsNullOrWhiteSpace(nameRoom))
                return ServiceResult<ClassRoom>.Failure("Tên lớp hoặc giảng viên không hợp lệ.");
            if (IsInformationTechnology ? projectWeight is < 1 or > 100 : projectWeight != 0)
                return ServiceResult<ClassRoom>.Failure("Môn CNTT phải có tỷ trọng dự án 1-100; môn khác để 0.");

            var room = ClassRoom.Create(subject, nameRoom.Trim(), lecturer, projectWeight);
            _classRooms.Add(room);
            MarkUpdated();
            return ServiceResult<ClassRoom>.Success(room);
        }
    }

    public class DepartmentMember : EntityBase
    {
        public Guid SchoolMemberId { get; private set; }
        [ForeignKey(nameof(SchoolMemberId))]
        public SchoolMember SchoolMember { get; private set; } = null!;

        public Guid DepartmentId { get; private set; }
        [ForeignKey(nameof(DepartmentId))]
        public SchoolDepartment SchoolDepartment { get; private set; } = null!;

        public JobTitle Title { get; private set; }

        private DepartmentMember() { }

        internal static DepartmentMember Create(Guid departmentId, SchoolMember member, JobTitle title) =>
            new() { DepartmentId = departmentId, SchoolMember = member, SchoolMemberId = member.Id, Title = title };
    }
    #endregion

    #region class management - lớp hành chính
    public class ClassManagement : EntityBase
    {
        public string Name { get; private set; } = string.Empty;
        public int AcademicYear { get; private set; }

        public Guid DepartmentId { get; private set; }
        [ForeignKey(nameof(DepartmentId))]
        public SchoolDepartment SchoolDepartment { get; private set; } = null!;

        public Guid AdviserId { get; private set; }
        [ForeignKey(nameof(AdviserId))]
        public DepartmentMember DepartmentMember { get; private set; } = null!;

        private readonly List<ClassManagementMember> _members = new();
        public IReadOnlyCollection<ClassManagementMember> Members => _members.AsReadOnly();

        private ClassManagement() { }

        internal static ClassManagement Create(Guid departmentId, string name, int year, DepartmentMember adviser) =>
            new()
            {
                DepartmentId = departmentId,
                Name = name,
                AcademicYear = year,
                AdviserId = adviser.Id,
                DepartmentMember = adviser
            };

        internal void ChangeAdviser(DepartmentMember adviser)
        {
            DepartmentMember = adviser;
            AdviserId = adviser.Id;
            MarkUpdated();
        }

        internal ClassManagementMember Add(SchoolMember student)
        {
            var member = ClassManagementMember.Create(Id, student);
            _members.Add(member);
            MarkUpdated();
            return member;
        }
    }

    public class ClassManagementMember : EntityBase
    {
        public Guid SchoolMemberId { get; private set; }
        [ForeignKey(nameof(SchoolMemberId))]
        public SchoolMember SchoolMember { get; private set; } = null!;

        public Guid ClassId { get; private set; }
        [ForeignKey(nameof(ClassId))]
        public ClassManagement ClassManagement { get; private set; } = null!;

        public AcademicTranscript Transcript { get; private set; } = null!;

        private ClassManagementMember() { }

        internal static ClassManagementMember Create(Guid classId, SchoolMember student)
        {
            var member = new ClassManagementMember { ClassId = classId, SchoolMember = student, SchoolMemberId = student.Id };
            member.Transcript = AcademicTranscript.Create(member.Id);
            return member;
        }
    }
    #endregion

    #region subject - môn học
    public class Subject : EntityBase
    {
        public string Name { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public bool IsOpen { get; private set; }

        public Guid DepartmentId { get; private set; }
        [ForeignKey(nameof(DepartmentId))]
        public SchoolDepartment SchoolDepartment { get; private set; } = null!;

        /// <summary>Kỹ năng (hoặc nhánh kỹ năng) mà người đạt môn được ghi nhận.</summary>
        public Guid SkillId { get; private set; }
        [ForeignKey(nameof(SkillId))]
        public Skill Skill { get; private set; } = null!;
        public SkillLevel TargetLevel { get; private set; }

        private readonly List<SubjectPrerequisite> _prerequisites = new();
        [InverseProperty(nameof(SubjectPrerequisite.Subject))]
        public IReadOnlyCollection<SubjectPrerequisite> Prerequisites => _prerequisites.AsReadOnly();

        private Subject() { }

        internal static Subject Create(Guid departmentId, string name, string description,
            Skill skill, SkillLevel targetLevel) =>
            new()
            {
                DepartmentId = departmentId,
                Name = name,
                Description = description,
                Skill = skill,
                SkillId = skill.Id,
                TargetLevel = targetLevel
            };

        internal ServiceResult AddPrerequisite(Subject required)
        {
            if (_prerequisites.Any(p => p.RequiredSubjectId == required.Id))
                return ServiceResult.Conflict("Môn bắt buộc đã được khai báo.");
            _prerequisites.Add(SubjectPrerequisite.Create(Id, required));
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal ServiceResult RemovePrerequisite(Guid requiredSubjectId)
        {
            if (_prerequisites.RemoveAll(p => p.RequiredSubjectId == requiredSubjectId) == 0)
                return ServiceResult.NotFound("Môn này không nằm trong danh sách bắt buộc.");
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal ServiceResult SetOpen(bool isOpen)
        {
            IsOpen = isOpen;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
    #endregion

    #region subject prerequisite - môn học bắt buộc
    [PrimaryKey(nameof(SubjectId), nameof(RequiredSubjectId))]
    public sealed class SubjectPrerequisite
    {
        public Guid SubjectId { get; private set; }
        [ForeignKey(nameof(SubjectId))]
        public Subject Subject { get; private set; } = null!;

        public Guid RequiredSubjectId { get; private set; }
        [ForeignKey(nameof(RequiredSubjectId))]
        [DeleteBehavior(DeleteBehavior.Restrict)]
        public Subject RequiredSubject { get; private set; } = null!;

        private SubjectPrerequisite() { }

        internal static SubjectPrerequisite Create(Guid subjectId, Subject required) =>
            new() { SubjectId = subjectId, RequiredSubjectId = required.Id, RequiredSubject = required };
    }
    #endregion

    #region classroom - lớp học phần
    /// <summary>Lớp học phần. Người gọi truyền UserId của mình để kiểm tra quyền.</summary>
    public class ClassRoom : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        public string NameRoom { get; private set; } = string.Empty;
        /// <summary>Tỷ trọng điểm dự án (%). Bằng 0 nếu môn không thuộc CNTT.</summary>
        public int ProjectWeight { get; private set; }
        public bool IsFinished { get; private set; }
        public DateTime? ProjectDueAtUtc { get; private set; }

        public Guid SubjectId { get; private set; }
        [ForeignKey(nameof(SubjectId))]
        public Subject Subject { get; private set; } = null!;

        public Guid LecturerId { get; private set; }
        [ForeignKey(nameof(LecturerId))]
        public DepartmentMember Lecturer { get; private set; } = null!;

        private readonly List<ClassRoomMember> _students = new();
        public IReadOnlyCollection<ClassRoomMember> Students => _students.AsReadOnly();
        private readonly List<StorageExam> _exams = new();
        public IReadOnlyCollection<StorageExam> Exams => _exams.AsReadOnly();
        private readonly List<StorageSubmit> _submits = new();
        public IReadOnlyCollection<StorageSubmit> Submits => _submits.AsReadOnly();
        private readonly List<SchoolProject> _projects = new();
        public IReadOnlyCollection<SchoolProject> Projects => _projects.AsReadOnly();

        private ClassRoom() { }

        internal static ClassRoom Create(Subject subject, string name, DepartmentMember lecturer, int projectWeight) =>
            new()
            {
                Subject = subject,
                SubjectId = subject.Id,
                NameRoom = name,
                Lecturer = lecturer,
                LecturerId = lecturer.Id,
                ProjectWeight = projectWeight
            };

        private bool IsLecturer(Guid userId) => Lecturer.SchoolMember.UserId == userId;

        private ClassRoomMember? FindStudent(Guid userId) =>
            _students.FirstOrDefault(s => s.ClassManagementMember.SchoolMember.UserId == userId);

        internal ServiceResult Enroll(ClassManagementMember student, bool needsProject)
        {
            if (IsFinished) return ServiceResult.Conflict("Lớp đã kết thúc.");
            if (_students.Any(s => s.ClassManagementMemberId == student.Id))
                return ServiceResult.Conflict("Sinh viên đã ở trong lớp.");
            var passed = student.Transcript.SubTables.Where(t => t.IsPassed).Select(t => t.SubjectId).ToHashSet();
            var missing = Subject.Prerequisites.Where(p => !passed.Contains(p.RequiredSubjectId)).ToList();
            if (missing.Count > 0)
                return ServiceResult.Failure("Cần đạt môn bắt buộc trước: " +
                    string.Join(", ", missing.Select(p => p.RequiredSubject.Name)) + ".");

            if (needsProject)
            {
                var project = SchoolProject.Create(Id, student, $"{Subject.Name} - {NameRoom}");
                if (!project.IsSuccess) return ServiceResult.Failure(project.Message);
                _projects.Add(project.Data!);
            }
            _students.Add(ClassRoomMember.Create(Id, student));
            MarkUpdated();
            return ServiceResult.Success();
        }

        public ServiceResult<StorageExam> CreateExam(Guid userId, string name, int weight, DateTime dueAtUtc,
            string localPath, string storagePath)
        {
            if (IsFinished || !IsLecturer(userId)) return ServiceResult<StorageExam>.Forbidden(Denied);
            if (string.IsNullOrWhiteSpace(name) || dueAtUtc <= DateTime.UtcNow)
                return ServiceResult<StorageExam>.Failure("Tên bài hoặc hạn nộp không hợp lệ.");
            if (weight < 1 || _exams.Sum(e => e.Weight) + weight + ProjectWeight > 100)
                return ServiceResult<StorageExam>.Failure("Tổng tỷ trọng không được vượt 100%.");

            var exam = StorageExam.Create(Id, name.Trim(), weight, dueAtUtc, localPath, storagePath);
            _exams.Add(exam);
            MarkUpdated();
            return ServiceResult<StorageExam>.Success(exam);
        }

        /// <summary>Sinh viên nộp bài; được nộp lại khi chưa chấm và còn hạn.</summary>
        public ServiceResult Submit(Guid userId, Guid examId, string localPath, string storagePath, DateTime nowUtc)
        {
            var student = FindStudent(userId);
            var exam = _exams.FirstOrDefault(e => e.Id == examId);
            if (IsFinished || student is null || exam is null) return ServiceResult.Forbidden(Denied);
            if (nowUtc > exam.DueAtUtc) return ServiceResult.Failure("Đã quá hạn nộp.");
            if (string.IsNullOrWhiteSpace(storagePath)) return ServiceResult.Failure("Thiếu tệp nộp.");

            var submit = _submits.FirstOrDefault(s => s.ExamId == examId &&
                s.ClassManagementMemberId == student.ClassManagementMemberId);
            if (submit is null)
                _submits.Add(StorageSubmit.Create(examId, student.ClassManagementMemberId, localPath, storagePath, nowUtc));
            else if (submit.Point is null)
                submit.Resubmit(localPath, storagePath, nowUtc);
            else
                return ServiceResult.Conflict("Bài đã được chấm.");

            return ServiceResult.Success();
        }

        public ServiceResult GradeSubmit(Guid userId, Guid submitId, double point)
        {
            var submit = _submits.FirstOrDefault(s => s.Id == submitId);
            if (IsFinished || !IsLecturer(userId) || submit is null) return ServiceResult.Forbidden(Denied);
            return submit.Grade(point);
        }

        public ServiceResult SetProjectDeadline(Guid userId, DateTime dueAtUtc)
        {
            if (IsFinished || !IsLecturer(userId) || ProjectWeight == 0) return ServiceResult.Forbidden(Denied);
            if (dueAtUtc <= DateTime.UtcNow) return ServiceResult.Failure("Hạn nộp phải ở tương lai.");
            ProjectDueAtUtc = dueAtUtc;
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal void ChangeLecturer(DepartmentMember lecturer)
        {
            Lecturer = lecturer;
            LecturerId = lecturer.Id;
            MarkUpdated();
        }

        public ServiceResult SubmitProject(Guid userId, string sourcePath, DateTime nowUtc)
        {
            var student = FindStudent(userId);
            var project = _projects.FirstOrDefault(p => p.ClassManagementMemberId == student?.ClassManagementMemberId);
            if (IsFinished || project is null) return ServiceResult.Forbidden(Denied);
            if (ProjectDueAtUtc is not { } due || nowUtc > due)
                return ServiceResult.Failure("Dự án chưa mở nộp hoặc đã quá hạn.");
            return project.Submit(sourcePath, nowUtc);
        }

        public ServiceResult GradeProject(Guid userId, Guid projectId, double point)
        {
            var project = _projects.FirstOrDefault(p => p.Id == projectId);
            if (IsFinished || !IsLecturer(userId) || project is null) return ServiceResult.Forbidden(Denied);
            return project.Grade(point);
        }

        /// <summary>Kết thúc lớp và đẩy điểm vào bảng điểm. Bài không nộp tính 0.</summary>
        public ServiceResult Finish(Guid userId, DateTime nowUtc)
        {
            if (IsFinished || !IsLecturer(userId)) return ServiceResult.Forbidden(Denied);
            if (_exams.Sum(e => e.Weight) + ProjectWeight != 100)
                return ServiceResult.Failure("Tổng tỷ trọng bài kiểm và dự án phải bằng 100%.");
            if (_exams.Any(e => e.DueAtUtc > nowUtc && _students.Any(s => !_submits.Any(x =>
                    x.ExamId == e.Id && x.ClassManagementMemberId == s.ClassManagementMemberId))))
                return ServiceResult.Conflict("Còn bài chưa đến hạn nộp.");
            if (_projects.Any(p => p.SubmittedAtUtc is null) && (ProjectDueAtUtc is not { } due || nowUtc <= due))
                return ServiceResult.Conflict("Dự án môn học chưa đến hạn nộp.");
            if (_submits.Any(s => s.Point is null) ||
                _projects.Any(p => p.SubmittedAtUtc is not null && p.Point is null))
                return ServiceResult.Conflict("Còn bài chưa chấm.");

            foreach (var student in _students)
            {
                var table = student.ClassManagementMember.Transcript.AddSubTable(SubjectId, Id);
                foreach (var exam in _exams)
                {
                    var point = _submits.FirstOrDefault(s => s.ExamId == exam.Id &&
                        s.ClassManagementMemberId == student.ClassManagementMemberId)?.Point ?? 0;
                    table.AddRow(exam.Name, exam.Id, null, point, exam.Weight);
                }
                var project = _projects.FirstOrDefault(p => p.ClassManagementMemberId == student.ClassManagementMemberId);
                if (project is not null)
                {
                    table.AddRow("Dự án môn học", null, project.Id, project.Point ?? 0, ProjectWeight);
                    // Môn CNTT: không nộp dự án thì rớt môn
                    if (project.SubmittedAtUtc is null) table.MarkFailed();
                    project.Close();
                }
            }

            IsFinished = true;
            MarkUpdated();
            return ServiceResult.Success();
        }

        /// <summary>
        /// Gọi sau Finish cho từng sinh viên: nếu đạt môn thì cập nhật kỹ năng vào tài khoản.
        /// Mỗi bảng điểm chỉ được áp dụng một lần.
        /// </summary>
        public ServiceResult RecordResult(User trainee)
        {
            if (!IsFinished) return ServiceResult.Conflict("Lớp chưa kết thúc.");
            var student = trainee is null ? null : FindStudent(trainee.Id);
            if (student is null) return ServiceResult.NotFound("Người này không thuộc lớp.");
            var table = student.ClassManagementMember.Transcript.SubTables
                .FirstOrDefault(t => t.ClassRoomId == Id);
            if (table is null) return ServiceResult.NotFound("Chưa có bảng điểm.");
            if (!table.IsPassed) return ServiceResult.Failure("Sinh viên chưa đạt môn.");
            if (table.IsSkillApplied) return ServiceResult.Conflict("Kết quả đã được áp dụng.");

            var result = trainee!.ApplySubjectSkill(Subject.SkillId, Subject.TargetLevel);
            if (result.IsSuccess) table.MarkSkillApplied();
            return result;
        }
    }

    public class ClassRoomMember : EntityBase
    {
        public Guid ClassRoomId { get; private set; }
        public Guid ClassManagementMemberId { get; private set; }
        [ForeignKey(nameof(ClassManagementMemberId))]
        public ClassManagementMember ClassManagementMember { get; private set; } = null!;

        private ClassRoomMember() { }

        internal static ClassRoomMember Create(Guid classRoomId, ClassManagementMember student) =>
            new() { ClassRoomId = classRoomId, ClassManagementMember = student, ClassManagementMemberId = student.Id };
    }
    #endregion

    #region storage exam / submit
    public class StorageExam : EntityBase
    {
        public Guid ClassRoomId { get; private set; }
        public string Name { get; private set; } = string.Empty;
        public int Weight { get; private set; }
        public DateTime DueAtUtc { get; private set; }
        public string LocalPath { get; private set; } = string.Empty;
        public string StoragePath { get; private set; } = string.Empty;

        private StorageExam() { }

        internal static StorageExam Create(Guid classRoomId, string name, int weight, DateTime dueAtUtc,
            string localPath, string storagePath) =>
            new()
            {
                ClassRoomId = classRoomId,
                Name = name,
                Weight = weight,
                DueAtUtc = dueAtUtc,
                LocalPath = localPath ?? string.Empty,
                StoragePath = storagePath ?? string.Empty
            };
    }

    public class StorageSubmit : EntityBase
    {
        public Guid ExamId { get; private set; }
        public Guid ClassManagementMemberId { get; private set; }
        public string LocalPath { get; private set; } = string.Empty;
        public string StoragePath { get; private set; } = string.Empty;
        public DateTime SubmittedAtUtc { get; private set; }
        public double? Point { get; private set; }

        private StorageSubmit() { }

        internal static StorageSubmit Create(Guid examId, Guid studentId, string localPath, string storagePath,
            DateTime nowUtc)
        {
            var submit = new StorageSubmit { ExamId = examId, ClassManagementMemberId = studentId };
            submit.Resubmit(localPath, storagePath, nowUtc);
            return submit;
        }

        internal void Resubmit(string localPath, string storagePath, DateTime nowUtc)
        {
            LocalPath = localPath ?? string.Empty;
            StoragePath = storagePath;
            SubmittedAtUtc = nowUtc;
            MarkUpdated();
        }

        internal ServiceResult Grade(double point)
        {
            if (point is not (>= 0 and <= 10)) return ServiceResult.Failure("Điểm phải từ 0 đến 10.");
            Point = point;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
    #endregion

    #region school project - dự án môn học
    /// <summary>Dự án môn học, mỗi sinh viên một dự án riêng.</summary>
    public class SchoolProject : EntityBase
    {
        public Guid ClassRoomId { get; private set; }
        public Guid ClassManagementMemberId { get; private set; }
        public Guid ProjectId { get; private set; }
        [ForeignKey(nameof(ProjectId))]
        public Project Project { get; private set; } = null!;
        public string SourcePath { get; private set; } = string.Empty;
        public DateTime? SubmittedAtUtc { get; private set; }
        public double? Point { get; private set; }

        private SchoolProject() { }

        internal static ServiceResult<SchoolProject> Create(Guid classRoomId, ClassManagementMember student, string title)
        {
            var project = Project.Create(title, title);
            if (!project.IsSuccess) return ServiceResult<SchoolProject>.Failure(project.Message);
            project.Data!.ChangeStatus(ProjectStatus.InProgress);

            return ServiceResult<SchoolProject>.Success(new SchoolProject
            {
                ClassRoomId = classRoomId,
                ClassManagementMemberId = student.Id,
                Project = project.Data!,
                ProjectId = project.Data!.Id
            });
        }

        internal ServiceResult Submit(string sourcePath, DateTime nowUtc)
        {
            if (Point is not null) return ServiceResult.Conflict("Dự án đã được chấm.");
            if (string.IsNullOrWhiteSpace(sourcePath)) return ServiceResult.Failure("Thiếu mã nguồn.");
            SourcePath = sourcePath.Trim();
            SubmittedAtUtc = nowUtc;
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal ServiceResult Grade(double point)
        {
            if (SubmittedAtUtc is null) return ServiceResult.Failure("Sinh viên chưa nộp dự án.");
            if (point is not (>= 0 and <= 10)) return ServiceResult.Failure("Điểm phải từ 0 đến 10.");
            Point = point;
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal void Close() =>
            Project.ChangeStatus(SubmittedAtUtc is null ? ProjectStatus.Cancelled : ProjectStatus.Completed);
    }
    #endregion

    #region Academic Transcript
    /// <summary>Bảng điểm của một sinh viên.</summary>
    public class AcademicTranscript : EntityBase
    {
        public Guid ClassManagementMemberId { get; private set; }

        private readonly List<SubTable> _subTables = new();
        public IReadOnlyCollection<SubTable> SubTables => _subTables.AsReadOnly();

        /// <summary>Trung bình các môn đã đạt, thang 10.</summary>
        [NotMapped]
        public double? Average => _subTables.Any(t => t.IsPassed)
            ? Math.Round(_subTables.Where(t => t.IsPassed).GroupBy(t => t.SubjectId)
                .Average(g => g.Max(t => t.Point)), 2)
            : null;

        private AcademicTranscript() { }

        internal static AcademicTranscript Create(Guid studentId) => new() { ClassManagementMemberId = studentId };

        internal SubTable AddSubTable(Guid subjectId, Guid classRoomId)
        {
            var table = SubTable.Create(Id, subjectId, classRoomId);
            _subTables.Add(table);
            MarkUpdated();
            return table;
        }
    }

    /// <summary>Điểm một môn trong một lớp học phần.</summary>
    public class SubTable : EntityBase
    {
        public Guid AcademicTranscriptId { get; private set; }
        public Guid SubjectId { get; private set; }
        [ForeignKey(nameof(SubjectId))]
        public Subject Subject { get; private set; } = null!;
        public Guid ClassRoomId { get; private set; }
        public bool ForcedFail { get; private set; }
        public bool IsSkillApplied { get; private set; }

        private readonly List<TableRow> _rows = new();
        public IReadOnlyCollection<TableRow> Rows => _rows.AsReadOnly();

        [NotMapped]
        public double Point => Math.Round(_rows.Sum(r => r.Point * r.Weight) / 100, 2);
        [NotMapped]
        public RatingExam Rating => ForcedFail ? RatingExam.F : TableRow.Rate(Point);
        [NotMapped]
        public bool IsPassed => Rating != RatingExam.F;

        private SubTable() { }

        internal static SubTable Create(Guid transcriptId, Guid subjectId, Guid classRoomId) =>
            new() { AcademicTranscriptId = transcriptId, SubjectId = subjectId, ClassRoomId = classRoomId };

        internal void AddRow(string name, Guid? examId, Guid? schoolProjectId, double point, int weight) =>
            _rows.Add(TableRow.Create(Id, name, examId, schoolProjectId, point, weight));

        internal void MarkFailed() => ForcedFail = true;
        internal void MarkSkillApplied()
        {
            IsSkillApplied = true;
            MarkUpdated();
        }
    }

    public class TableRow : EntityBase
    {
        public Guid SubTableId { get; private set; }
        public string Name { get; private set; } = string.Empty;
        public Guid? ExamId { get; private set; }
        [ForeignKey(nameof(ExamId))]
        public StorageExam? StorageExam { get; private set; }
        public Guid? SchoolProjectId { get; private set; }
        public double Point { get; private set; }
        public int Weight { get; private set; }
        public RatingExam RatingExam { get; private set; }

        private TableRow() { }

        internal static TableRow Create(Guid subTableId, string name, Guid? examId, Guid? projectId,
            double point, int weight) =>
            new()
            {
                SubTableId = subTableId,
                Name = name,
                ExamId = examId,
                SchoolProjectId = projectId,
                Point = point,
                Weight = weight,
                RatingExam = Rate(point)
            };

        // Thang 10: A từ 8.5, B từ 7, C từ 5.5, D từ 4, còn lại F
        internal static RatingExam Rate(double point) => point switch
        {
            >= 8.5 => RatingExam.A,
            >= 7 => RatingExam.B,
            >= 5.5 => RatingExam.C,
            >= 4 => RatingExam.D,
            _ => RatingExam.F
        };
    }
    #endregion
}