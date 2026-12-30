namespace TaskMind.ApplicationLayer.Models.Companies;

/// <summary>
///     Fields used to create a contract or propose exchange terms.
/// <para>VI: Tạo hợp đồng hoặc đề xuất điều khoản trao đổi.</para>
/// </summary>
public sealed record ContractRequest(string Title, string Terms, decimal? Amount, DateOnly? StartsOn, DateOnly? EndsOn);
