using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayers.Commons
{
    public abstract class EntityBase
    {
        [Key]
        public Guid Id { get; private init; } = Guid.NewGuid();
        public DateTime CreateAt { get; private set; } = DateTime.UtcNow;
        public DateTime UpdateAt { get; private set; } = DateTime.UtcNow;
    }
}
