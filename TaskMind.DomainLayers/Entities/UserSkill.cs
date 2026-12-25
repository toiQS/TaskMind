using Microsoft.EntityFrameworkCore;

namespace TaskMind.DomainLayers.Entities
{
    /// <summary>Kỹ năng mà một người dùng đã ghi nhận.</summary>
    [PrimaryKey(nameof(UserId), nameof(SkillId))]
    public sealed class UserSkill
    {
        public Guid UserId { get; private set; }
        public Guid SkillId { get; private set; }
        public DateTime RecordedAt { get; private set; }

        private UserSkill() { }

        private UserSkill(Guid userId, Guid skillId)
        {
            UserId = userId;
            SkillId = skillId;
            RecordedAt = DateTime.UtcNow;
        }

        internal static UserSkill Create(Guid userId, Guid skillId) => new(userId, skillId);
    }
}