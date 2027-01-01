using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities;

    /// <summary>Số liệu đóng góp do tầng ứng dụng tổng hợp từ yêu cầu và commit.</summary>
    public sealed record ContributionData(string ProjectTitle, int CompletedRequirements,
        int CompletedWeight, int CommitCount);
