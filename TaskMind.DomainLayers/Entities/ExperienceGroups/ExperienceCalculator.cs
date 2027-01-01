using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ExperienceGroups;

    public static class ExperienceCalculator
    {
        /// <summary>Tổng thời gian làm việc, các hợp đồng chồng lấn chỉ tính một lần.</summary>
        public static TimeSpan TotalWorkTime(IEnumerable<WorkExperience> items, DateTime nowUtc)
        {
            var total = TimeSpan.Zero;
            var coveredUntil = DateTime.MinValue;
            foreach (var item in items.OrderBy(i => i.StartDateUtc))
            {
                var end = item.EndDateUtc is { } e && e < nowUtc ? e : nowUtc;
                var start = item.StartDateUtc > coveredUntil ? item.StartDateUtc : coveredUntil;
                if (end <= start) continue;
                total += end - start;
                coveredUntil = end;
            }
            return total;
        }
    }
