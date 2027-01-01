using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.SchoolGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities;

public partial class School : EntityBase
{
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
            if (!result.IsSuccess) return result;
            foreach (var department in _departments)
                department.RemoveMember(member.Id);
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
            var staff = department?.FindStaff(departmentMemberId);
            if (cls is null || staff is null) return ServiceResult.Forbidden(Denied);
            cls.ChangeAdviser(staff);
            return ServiceResult.Success();
        }

        public ServiceResult ChangeLecturer(Guid actorUserId, Guid departmentId, Guid classRoomId, Guid departmentMemberId)
        {
            var department = ManagedDepartment(actorUserId, departmentId);
            var room = department?.FindClassRoom(classRoomId);
            var staff = department?.FindStaff(departmentMemberId);
            if (room is null || room.IsFinished || staff is null) return ServiceResult.Forbidden(Denied);
            room.ChangeLecturer(staff);
            SyncChats();
            return ServiceResult.Success();
        }
        #endregion


}
