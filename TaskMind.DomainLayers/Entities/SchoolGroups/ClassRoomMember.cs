using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

    public class ClassRoomMember : EntityBase
    {
        public Guid ClassRoomId { get; private set; }
        public Guid ClassManagementMemberId { get; private set; }
        [ForeignKey(nameof(ClassManagementMemberId))]
        public ClassManagementMember ClassManagementMember { get; private set; } = null!;

        private ClassRoomMember() { }

        internal static ClassRoomMember Create(Guid classRoomId, ClassManagementMember student) =>
            new() { ClassRoomId = classRoomId, ClassManagementMember = student, ClassManagementMemberId = student.Id };
    }
