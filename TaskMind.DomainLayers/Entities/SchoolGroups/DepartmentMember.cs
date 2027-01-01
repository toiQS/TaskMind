using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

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

        internal void Revoke() => UpdateStatus(EntityStatus.Deleted);
    }
