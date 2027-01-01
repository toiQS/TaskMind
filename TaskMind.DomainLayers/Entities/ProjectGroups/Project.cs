using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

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

        internal static ServiceResult<Project> Create(string title, string description)
        {
            if (string.IsNullOrWhiteSpace(title))
                return ServiceResult<Project>.Failure("Tên dự án không được để trống.");
            return ServiceResult<Project>.Success(new Project(title, description));
        }

        internal ServiceResult<Project> ChangeStatus(ProjectStatus status)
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

        internal ServiceResult<Project> AddMilestone(string title, DateTimeOffset? dueAtUtc)
        {
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return ServiceResult<Project>.Failure("Dự án đã kết thúc.");
            if (string.IsNullOrWhiteSpace(title))
                return ServiceResult<Project>.Failure("Tên mốc không được để trống.");
            _milestones.Add(new ProjectMilestone(Id, title.Trim(), dueAtUtc)); MarkUpdated();
            return ServiceResult<Project>.Success(this);
        }

        internal ServiceResult<Project> UpdateDetails(string title, string description)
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
