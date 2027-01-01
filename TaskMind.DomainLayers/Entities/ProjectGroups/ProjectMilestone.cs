using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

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

        internal ServiceResult<ProjectMilestone> AddRequirement(string title, int weight, Skill? technology = null)
        {
            if (string.IsNullOrWhiteSpace(title) || weight is < 1 or > 100)
                return ServiceResult<ProjectMilestone>.Failure("Cần tiêu đề và trọng số từ 1 đến 100.");
            if (technology is not null && (!technology.IsApproved || technology.Status != EntityStatus.Active ||
                technology.ParentSkillId is null))
                return ServiceResult<ProjectMilestone>.Failure("Công nghệ phải là nhánh kỹ năng đã duyệt.");
            _requirements.Add(new ProjectMilestoneRequirement(Id, title.Trim(), weight, technology?.Id)); MarkUpdated();
            return ServiceResult<ProjectMilestone>.Success(this);
        }

    }
