using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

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

        internal static SchoolDepartment Create(School school, string name, bool isInformationTechnology) =>
            new()
            {
                School = school,
                SchoolId = school.Id,
                Name = name,
                IsInformationTechnology = isInformationTechnology
            };

        internal Subject? FindSubject(Guid id) => _subjects.FirstOrDefault(s => s.Id == id);
        internal ClassManagement? FindClass(Guid id) => _classManagements.FirstOrDefault(c => c.Id == id);
        internal ClassRoom? FindClassRoom(Guid id) => _classRooms.FirstOrDefault(r => r.Id == id);
        internal DepartmentMember? FindStaff(Guid id) =>
            _members.FirstOrDefault(m => m.Id == id && m.Status == EntityStatus.Active);

        internal void RemoveMember(Guid schoolMemberId)
        {
            var staff = _members.Where(m => m.SchoolMemberId == schoolMemberId &&
                m.Status == EntityStatus.Active).ToList();
            if (staff.Count == 0) return;

            foreach (var member in staff)
                member.Revoke();
            MarkUpdated();
        }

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
            var subject = Subject.Create(this, name.Trim(), description?.Trim() ?? string.Empty, skill, targetLevel);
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
