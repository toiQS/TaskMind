using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.SkillGroups
{
    #region branch skill
    /// <summary>Nhánh công nghệ người dùng đã dùng trong dự án hoàn thành. Cần chỉ mục duy nhất (UserId, SkillId).</summary>
    public class UserBranchSkill : EntityBase
    {
        public Guid UserId { get; private set; }
        public Guid SkillId { get; private set; }
        public Guid RootSkillId { get; private set; }
        /// <summary>Độ thuần thục: tổng trọng số yêu cầu đã làm.</summary>
        public int Proficiency { get; private set; }
        public bool IsMarkedForTest { get; private set; }




        private UserBranchSkill() { }

        /// <summary>Cấp nhánh không vượt cấp kỹ năng chính; null nếu chưa có kỹ năng chính.</summary>
        public SkillLevel? LevelFor(User user)
        {
            var main = user.Skills.FirstOrDefault(s => s.SkillId == RootSkillId);
            if (user.Id != UserId || main is null) return null;
            var own = Proficiency switch
            {
                >= 1000 => SkillLevel.Expert,
                >= 600 => SkillLevel.Advanced,
                >= 300 => SkillLevel.Intermediate,
                >= 100 => SkillLevel.Basic,
                _ => SkillLevel.Beginner
            };
            return own.GetRank() <= main.Level.GetRank() ? own : main.Level;
        }

        public ServiceResult Mark(Guid userId, bool marked)
        {
            if (userId != UserId) return ServiceResult.Forbidden();
            IsMarkedForTest = marked;
            MarkUpdated();
            return ServiceResult.Success();
        }

        /// <summary>Tính lại từ toàn bộ dự án, nên gọi nhiều lần không bị cộng trùng.</summary>
        /// <param name="memberIds">Mọi Id thành viên dự án (công ty và cá nhân) của user.</param>
        /// <returns>Các nhánh mới cần thêm vào DbContext.</returns>
        public static IReadOnlyList<UserBranchSkill> Sync(Guid userId, IReadOnlySet<Guid> memberIds,
            IEnumerable<Project> projects, IReadOnlyDictionary<Guid, Skill> skills,
            IReadOnlyCollection<UserBranchSkill> existing)
        {
            var totals = projects
                .Where(p => p.ProjectStatus == ProjectStatus.Completed)
                .SelectMany(p => p.Milestones)
                .SelectMany(m => m.Requirements)
                .Where(r => r.IsCompleted && r.SkillId is not null &&
                    r.AssigneeMemberId is { } id && memberIds.Contains(id))
                .DistinctBy(r => r.Id)
                .GroupBy(r => r.SkillId!.Value, r => r.Weight);

            var added = new List<UserBranchSkill>();
            foreach (var group in totals)
            {
                if (!skills.TryGetValue(group.Key, out var skill) || skill.ParentSkillId is null) continue;
                var item = existing.FirstOrDefault(b => b.UserId == userId && b.SkillId == skill.Id);
                if (item is null)
                    added.Add(item = new UserBranchSkill { UserId = userId, SkillId = skill.Id });
                item.RootSkillId = RootOf(skill, skills);
                item.Proficiency = group.Sum();
                item.MarkUpdated();
            }
            return added;
        }

        internal static Guid RootOf(Skill skill, IReadOnlyDictionary<Guid, Skill> skills)
        {
            while (skill.ParentSkillId is { } parentId && skills.TryGetValue(parentId, out var parent))
                skill = parent;
            return skill.Id;
        }
    }
    #endregion
}
