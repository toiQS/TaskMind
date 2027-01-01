using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.SchoolGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities;

public partial class School : EntityBase
{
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


}
