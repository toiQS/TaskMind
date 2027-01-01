using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

    public class StorageSubmit : EntityBase
    {
        public Guid ExamId { get; private set; }
        public Guid ClassManagementMemberId { get; private set; }
        public string LocalPath { get; private set; } = string.Empty;
        public string StoragePath { get; private set; } = string.Empty;
        public DateTime SubmittedAtUtc { get; private set; }
        public double? Point { get; private set; }

        private StorageSubmit() { }

        internal static StorageSubmit Create(Guid examId, Guid studentId, string localPath, string storagePath,
            DateTime nowUtc)
        {
            var submit = new StorageSubmit { ExamId = examId, ClassManagementMemberId = studentId };
            submit.Resubmit(localPath, storagePath, nowUtc);
            return submit;
        }

        internal void Resubmit(string localPath, string storagePath, DateTime nowUtc)
        {
            LocalPath = localPath ?? string.Empty;
            StoragePath = storagePath;
            SubmittedAtUtc = nowUtc;
            MarkUpdated();
        }

        internal ServiceResult Grade(double point)
        {
            if (point is not (>= 0 and <= 10)) return ServiceResult.Failure("Điểm phải từ 0 đến 10.");
            Point = point;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
