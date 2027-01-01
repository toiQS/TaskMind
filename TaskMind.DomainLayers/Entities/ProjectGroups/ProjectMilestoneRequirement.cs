using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

    public sealed class ProjectMilestoneRequirement : EntityBase
    {
        public Guid MilestoneId { get; private set; }
        [ForeignKey(nameof(MilestoneId))]
        public ProjectMilestone Milestone { get; private set; } = null!;
        public string Title { get; private set; } = string.Empty;
        public int Weight { get; private set; }
        public Guid? AssigneeMemberId { get; private set; }
        /// <summary>Nhánh công nghệ dùng cho yêu cầu này.</summary>
        public Guid? SkillId { get; private set; }
        public bool IsCompleted { get; private set; }

        private ProjectMilestoneRequirement() { }
        internal ProjectMilestoneRequirement(Guid milestoneId, string title, int weight, Guid? skillId = null)
        {
            SkillId = skillId;
            MilestoneId = milestoneId;
            Title = title;
            Weight = weight;
        }

        internal ServiceResult Assign(Guid memberId)
        {
            if (memberId == Guid.Empty || IsCompleted)
                return ServiceResult.Failure("Không thể giao yêu cầu này.");
            AssigneeMemberId = memberId; MarkUpdated();
            return ServiceResult.Success();
        }

        internal ServiceResult Complete()
        {
            if (IsCompleted) return ServiceResult.Conflict("Yêu cầu đã hoàn thành.");
            IsCompleted = true; MarkUpdated();
            return ServiceResult.Success();
        }

    }
