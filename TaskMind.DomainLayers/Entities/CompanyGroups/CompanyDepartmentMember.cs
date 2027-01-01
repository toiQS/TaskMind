using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

    /// <summary>Giữ lại bản ghi cũ để có lịch sử điều chuyển.</summary>
    public class CompanyDepartmentMember : EntityBase
    {
        public Guid DepartmentId { get; private set; }
        public Guid CompanyMemberId { get; private set; }
        /// <summary>Giá trị trong enum vị trí của phòng ban.</summary>
        public int PositionCode { get; private set; }

        private CompanyDepartmentMember() { }

        internal static CompanyDepartmentMember Create(Guid departmentId, Guid companyMemberId, int positionCode) =>
            new() { DepartmentId = departmentId, CompanyMemberId = companyMemberId, PositionCode = positionCode };
    }
