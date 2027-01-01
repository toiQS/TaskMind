using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.AccountGroups;

    /// <summary>Kỹ năng của một người dùng kèm cấp độ.</summary>
    public class UserSkill : EntityBase
    {
        public Guid UserId { get; private set; }
        public Guid SkillId { get; private set; }
        public SkillLevel Level { get; private set; }

        private UserSkill() { }

        internal static UserSkill Create(Guid userId, Guid skillId, SkillLevel level) =>
            new() { UserId = userId, SkillId = skillId, Level = level };

        internal ServiceResult Upgrade()
        {
            if (Level == SkillLevel.Expert)
                return ServiceResult.Conflict("Kỹ năng đã ở cấp cao nhất.");

            Level = Level.Next();
            MarkUpdated();
            return ServiceResult.Success("Nâng cấp kỹ năng thành công.");
        }

        internal void RaiseTo(SkillLevel level)
        {
            if (level.GetRank() <= Level.GetRank()) return;
            Level = level;
            MarkUpdated();
        }

        internal ServiceResult Downgrade(int steps)
        {
            if (steps <= 0)
                return ServiceResult.Failure("Số bậc hạ cấp phải lớn hơn 0.");
            if (Level == SkillLevel.Beginner)
                return ServiceResult.Conflict("Kỹ năng đã ở cấp thấp nhất.");

            Level = Level.Downgrade(steps);
            MarkUpdated();
            return ServiceResult.Success("Hạ cấp kỹ năng thành công.");
        }
    }
