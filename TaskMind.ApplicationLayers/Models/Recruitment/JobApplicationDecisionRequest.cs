namespace TaskMind.ApplicationLayer.Models.Recruitment;

/// <summary>
///     Moves a job application to its next recruitment status.
/// <para>VI: Chuyển đơn ứng tuyển sang trạng thái tuyển dụng tiếp theo.</para>
/// </summary>
public sealed record JobApplicationDecisionRequest(string Status, string Note);
