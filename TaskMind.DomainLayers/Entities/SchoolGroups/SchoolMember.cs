using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

    public class SchoolMember : EntityBase
    {
        public Guid UserId { get; private set; }
        [ForeignKey(nameof(UserId))]
        public User User { get; private set; } = null!;

        public Guid SchoolId { get; private set; }
        [ForeignKey(nameof(SchoolId))]
        public School School { get; private set; } = null!;

        public SchoolRole Role { get; private set; }

        private SchoolMember() { }

        internal static SchoolMember Create(Guid schoolId, Guid userId, SchoolRole role) =>
            new() { SchoolId = schoolId, UserId = userId, Role = role };
    }
