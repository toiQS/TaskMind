namespace TaskMind.DomainLayers.Enums
{
    public enum SkillCategory
    {
        ProgrammingLanguage,
        Framework,
        SoftSkill,
        Tool,
        Other
    }

    public enum SkillLevel
    {
        Beginner = 1,
        /// <summary>Giữ nguyên mã 1-4 của các cấp đã lưu; thứ tự nghiệp vụ lấy từ GetRank().</summary>
        Basic = 5,
        Intermediate = 2,
        Advanced = 3,
        Expert = 4
    }

    public enum SkillLevelRequestStatus { Pending, Approved, Rejected }
    public enum SkillReflectionStatus { Pending, Approved, Rejected }

    public static class SkillLevelExtensions
    {
        public static int GetRank(this SkillLevel level) => level switch
        {
            SkillLevel.Beginner => 1,
            SkillLevel.Basic => 2,
            SkillLevel.Intermediate => 3,
            SkillLevel.Advanced => 4,
            SkillLevel.Expert => 5,
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Cấp kỹ năng không hợp lệ.")
        };

        public static SkillLevel FromRank(int rank) => rank switch
        {
            1 => SkillLevel.Beginner,
            2 => SkillLevel.Basic,
            3 => SkillLevel.Intermediate,
            4 => SkillLevel.Advanced,
            5 => SkillLevel.Expert,
            _ => throw new ArgumentOutOfRangeException(nameof(rank), rank, "Thứ hạng kỹ năng phải từ 1 đến 5.")
        };

        public static SkillLevel Next(this SkillLevel level) =>
            FromRank(level.GetRank() + 1);

        public static SkillLevel Downgrade(this SkillLevel level, int steps)
        {
            if (steps < 0)
                throw new ArgumentOutOfRangeException(nameof(steps), "Số bậc hạ cấp không được âm.");
            return FromRank(Math.Max(1, level.GetRank() - steps));
        }
    }
}
