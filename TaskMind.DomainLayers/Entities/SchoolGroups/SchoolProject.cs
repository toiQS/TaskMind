using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

    /// <summary>Dự án môn học, mỗi sinh viên một dự án riêng.</summary>
    public class SchoolProject : EntityBase
    {
        public Guid ClassRoomId { get; private set; }
        public Guid ClassManagementMemberId { get; private set; }
        public Guid ProjectId { get; private set; }
        [ForeignKey(nameof(ProjectId))]
        public Project Project { get; private set; } = null!;
        public string SourcePath { get; private set; } = string.Empty;
        public DateTime? SubmittedAtUtc { get; private set; }
        public double? Point { get; private set; }

        private SchoolProject() { }

        internal static ServiceResult<SchoolProject> Create(Guid classRoomId, ClassManagementMember student, string title)
        {
            var project = Project.Create(title, title);
            if (!project.IsSuccess) return ServiceResult<SchoolProject>.Failure(project.Message);
            project.Data!.ChangeStatus(ProjectStatus.InProgress);

            return ServiceResult<SchoolProject>.Success(new SchoolProject
            {
                ClassRoomId = classRoomId,
                ClassManagementMemberId = student.Id,
                Project = project.Data!,
                ProjectId = project.Data!.Id
            });
        }

        internal ServiceResult Submit(string sourcePath, DateTime nowUtc)
        {
            if (Point is not null) return ServiceResult.Conflict("Dự án đã được chấm.");
            if (string.IsNullOrWhiteSpace(sourcePath)) return ServiceResult.Failure("Thiếu mã nguồn.");
            SourcePath = sourcePath.Trim();
            SubmittedAtUtc = nowUtc;
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal ServiceResult Grade(double point)
        {
            if (SubmittedAtUtc is null) return ServiceResult.Failure("Sinh viên chưa nộp dự án.");
            if (point is not (>= 0 and <= 10)) return ServiceResult.Failure("Điểm phải từ 0 đến 10.");
            Point = point;
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal void Close() =>
            Project.ChangeStatus(SubmittedAtUtc is null ? ProjectStatus.Cancelled : ProjectStatus.Completed);
    }
