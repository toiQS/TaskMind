using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.SchoolGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities;

public partial class School : EntityBase
{
        #region khoa / bộ môn
        public ServiceResult<SchoolDepartment> CreateDepartment(Guid actorUserId, string name, bool isInformationTechnology)
        {
            if (!IsAdmin(actorUserId)) return ServiceResult<SchoolDepartment>.Forbidden(Denied);
            if (string.IsNullOrWhiteSpace(name)) return ServiceResult<SchoolDepartment>.Failure("Tên khoa không được để trống.");
            if (_departments.Any(d => string.Equals(d.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)))
                return ServiceResult<SchoolDepartment>.Conflict("Khoa đã tồn tại.");

            var schoolDepartment = SchoolDepartment.Create(this, name.Trim(), isInformationTechnology);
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


}
