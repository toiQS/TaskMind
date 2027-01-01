using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.SchoolGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities;

public partial class School : EntityBase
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

        public ServiceResult UpdateInformation(Guid actorUserId, string name, string field,
            string email, string phone, Address address)
        {
            if (!IsAdmin(actorUserId))
                return ServiceResult.Forbidden(Denied);
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || address is null)
                return ServiceResult.Failure("Thiếu tên, email hoặc địa chỉ.");

            SchoolName = name.Trim();
            Field = field?.Trim() ?? string.Empty;
            Email = email.Trim();
            Phone = phone?.Trim() ?? string.Empty;
            Address = address;
            MarkUpdated();
            return ServiceResult.Success();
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
                    m.Status == EntityStatus.Active &&
                    m.Title is (JobTitle.DepartmentManager or JobTitle.DeputyDepartmentManager))
                ? department : null;
        }


}
