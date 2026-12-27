using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities
{

    #region project
    public class Project : EntityBase
    {
        public string Title { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public ProjectStatus ProjectStatus { get; private set; }
        private readonly List<ProjectMilestone> _milestones = new();
        public IReadOnlyCollection<ProjectMilestone> Milestones => _milestones.AsReadOnly();

        private Project() { }
        private Project(string title, string description)
        {
            Title = title;
            Description = description;
            ProjectStatus = ProjectStatus.Pending;
        }
        
        public static ServiceResult<Project> Create(string title, string description)
        {
            if (string.IsNullOrWhiteSpace(title))
                return ServiceResult<Project>.Failure("Tên dự án không được để trống.");
            return ServiceResult<Project>.Success(new Project(title, description));
        }

        public ServiceResult<Project> ChangeStatus(ProjectStatus status)
        {
            var allowed = (ProjectStatus, status) switch
            {
                (ProjectStatus.Pending, ProjectStatus.InProgress or ProjectStatus.Cancelled) => true,
                (ProjectStatus.InProgress, ProjectStatus.Paused or ProjectStatus.Completed or ProjectStatus.Cancelled) => true,
                (ProjectStatus.Paused, ProjectStatus.InProgress or ProjectStatus.Cancelled) => true,
                _ => false
            };
            if (!allowed) return ServiceResult<Project>.Failure("Không thể chuyển sang trạng thái này.");
            ProjectStatus = status; MarkUpdated();
            return ServiceResult<Project>.Success(this);
        }

        public ServiceResult<Project> AddMilestone(string title, DateTimeOffset? dueAtUtc)
        {
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return ServiceResult<Project>.Failure("Dự án đã kết thúc.");
            if (string.IsNullOrWhiteSpace(title))
                return ServiceResult<Project>.Failure("Tên mốc không được để trống.");
            _milestones.Add(new ProjectMilestone(Id, title.Trim(), dueAtUtc)); MarkUpdated();
            return ServiceResult<Project>.Success(this);
        }

        public ServiceResult<Project> UpdateDetails(string title, string description)
        {
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return ServiceResult<Project>.Failure("Không thể cập nhật dự án đã kết thúc.");
            if (string.IsNullOrWhiteSpace(title))
                return ServiceResult<Project>.Failure("Tên dự án không được để trống.");
            Title = title.Trim();
            Description = description?.Trim() ?? string.Empty; MarkUpdated();
            return ServiceResult<Project>.Success(this);
        }


    }
    #endregion

    #region milestone
    public class ProjectMilestone : EntityBase
    {
        public Guid ProjectId { get; private set; }
        [ForeignKey(nameof(ProjectId))]
        public Project Project { get; private set; } = null!;
        public string Title { get; private set; } = string.Empty;
        public DateTimeOffset? DueAtUtc { get; private set; }

        private readonly List<ProjectMilestoneRequirement> _requirements = new();
        public IReadOnlyCollection<ProjectMilestoneRequirement> Requirements => _requirements.AsReadOnly();

        public int TotalWeight => _requirements.Sum(item => item.Weight);
        public int CompletedWeight => _requirements.Where(item => item.IsCompleted).Sum(item => item.Weight);
        public int ProgressPercent => TotalWeight == 0
            ? 0
            : (int)Math.Round(CompletedWeight * 100d / TotalWeight, MidpointRounding.AwayFromZero);

        private ProjectMilestone() { }
        internal ProjectMilestone(Guid projectId, string title, DateTimeOffset? dueAtUtc)
        {
            ProjectId = projectId;
            Title = title;
            DueAtUtc = dueAtUtc;
        }

        public ServiceResult<ProjectMilestone> AddRequirement(string title, int weight)
        {
            if (string.IsNullOrWhiteSpace(title) || weight is < 1 or > 100)
                return ServiceResult<ProjectMilestone>.Failure("Cần tiêu đề và trọng số từ 1 đến 100.");
            _requirements.Add(new ProjectMilestoneRequirement(Id, title.Trim(), weight)); MarkUpdated();
            return ServiceResult<ProjectMilestone>.Success(this);
        }

    }
    #endregion


    #region miles requirement
    public sealed class ProjectMilestoneRequirement : EntityBase
    {
        public Guid MilestoneId { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public int Weight { get; private set; }
        public Guid? AssigneeAccountId { get; private set; }
        [ForeignKey(nameof(AssigneeAccountId))]
        public Account? AssigneeAccount { get; private set; }
        public bool IsCompleted { get; private set; }

        private ProjectMilestoneRequirement() { }
        internal ProjectMilestoneRequirement(Guid milestoneId, string title, int weight)
        {
            MilestoneId = milestoneId;
            Title = title;
            Weight = weight;
        }

        public ServiceResult Assign(Guid accountId)
        {
            if (accountId == Guid.Empty || IsCompleted)
                return ServiceResult.Failure("Không thể giao yêu cầu này.");
            AssigneeAccountId = accountId; MarkUpdated();
            return ServiceResult.Success();
        }

        public ServiceResult Complete()
        {
            if (IsCompleted) return ServiceResult.Conflict("Yêu cầu đã hoàn thành.");
            IsCompleted = true; MarkUpdated();
            return ServiceResult.Success();
        }

    }
    #endregion

}