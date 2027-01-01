using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

    public class ClassManagementMember : EntityBase
    {
        public Guid SchoolMemberId { get; private set; }
        [ForeignKey(nameof(SchoolMemberId))]
        public SchoolMember SchoolMember { get; private set; } = null!;

        public Guid ClassId { get; private set; }
        [ForeignKey(nameof(ClassId))]
        public ClassManagement ClassManagement { get; private set; } = null!;

        public AcademicTranscript Transcript { get; private set; } = null!;

        private ClassManagementMember() { }

        internal static ClassManagementMember Create(Guid classId, SchoolMember student)
        {
            var member = new ClassManagementMember { ClassId = classId, SchoolMember = student, SchoolMemberId = student.Id };
            member.Transcript = AcademicTranscript.Create(member.Id);
            return member;
        }
    }
