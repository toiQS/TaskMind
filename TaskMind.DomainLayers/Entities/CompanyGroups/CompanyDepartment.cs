using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

    public class CompanyDepartment : EntityBase
    {
        public Guid CompanyId { get; private set; }
        [ForeignKey(nameof(CompanyId))]
        public Company Company { get; private set; } = null!;
        public DepartmentType Type { get; private set; }
        public string Name { get; private set; } = string.Empty;

        private readonly List<CompanyDepartmentMember> _members = new();
        public IReadOnlyCollection<CompanyDepartmentMember> Members => _members.AsReadOnly();

        private CompanyDepartment() { }

        internal static CompanyDepartment Create(Guid companyId, DepartmentType type, string name) =>
            new() { CompanyId = companyId, Type = type, Name = name };

        internal void Add(Guid companyMemberId, int positionCode)
        {
            _members.Add(CompanyDepartmentMember.Create(Id, companyMemberId, positionCode));
            MarkUpdated();
        }

        internal void Remove(Guid companyMemberId)
        {
            foreach (var member in _members.Where(m =>
                         m.CompanyMemberId == companyMemberId && m.Status == EntityStatus.Active))
                member.UpdateStatus(EntityStatus.Deleted);
        }
    }
