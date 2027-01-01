using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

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

        internal static Subject Create(SchoolDepartment department, string name, string description,
            Skill skill, SkillLevel targetLevel) =>
            new()
            {
                SchoolDepartment = department,
                DepartmentId = department.Id,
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
