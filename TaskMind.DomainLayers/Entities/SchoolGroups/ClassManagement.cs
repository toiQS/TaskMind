using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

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
