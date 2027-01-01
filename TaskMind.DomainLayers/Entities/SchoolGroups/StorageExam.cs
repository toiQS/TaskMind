using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

    public class StorageExam : EntityBase
    {
        public Guid ClassRoomId { get; private set; }
        public string Name { get; private set; } = string.Empty;
        public int Weight { get; private set; }
        public DateTime DueAtUtc { get; private set; }
        public string LocalPath { get; private set; } = string.Empty;
        public string StoragePath { get; private set; } = string.Empty;

        private StorageExam() { }

        internal static StorageExam Create(Guid classRoomId, string name, int weight, DateTime dueAtUtc,
            string localPath, string storagePath) =>
            new()
            {
                ClassRoomId = classRoomId,
                Name = name,
                Weight = weight,
                DueAtUtc = dueAtUtc,
                LocalPath = localPath ?? string.Empty,
                StoragePath = storagePath ?? string.Empty
            };
    }
