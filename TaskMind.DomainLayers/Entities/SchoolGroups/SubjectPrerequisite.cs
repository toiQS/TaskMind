using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

    [PrimaryKey(nameof(SubjectId), nameof(RequiredSubjectId))]
    public sealed class SubjectPrerequisite
    {
        public Guid SubjectId { get; private set; }
        [ForeignKey(nameof(SubjectId))]
        public Subject Subject { get; private set; } = null!;

        public Guid RequiredSubjectId { get; private set; }
        [ForeignKey(nameof(RequiredSubjectId))]
        [DeleteBehavior(DeleteBehavior.Restrict)]
        public Subject RequiredSubject { get; private set; } = null!;

        private SubjectPrerequisite() { }

        internal static SubjectPrerequisite Create(Guid subjectId, Subject required) =>
            new() { SubjectId = subjectId, RequiredSubjectId = required.Id, RequiredSubject = required };
    }
