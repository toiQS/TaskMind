namespace TaskMind.ApplicationLayer.Models.Companies;

/// <summary>
///     Agreement or exchange contract between parties.
/// <para>VI: Thỏa thuận hoặc hợp đồng trao đổi giữa các bên.</para>
/// </summary>
public sealed record ContractResult(Guid Id, string Title, string Status, DateOnly? StartsOn, DateOnly? EndsOn, decimal? Amount);
