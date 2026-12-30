namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Promotes a reviewed revision to the requested target environment.
/// <para>VI: Phát hành bản sửa đổi đã xem xét lên môi trường đích được yêu cầu.</para>
/// </summary>
public sealed record ProjectPromotionRequest(Guid RevisionId, string TargetEnvironment);
