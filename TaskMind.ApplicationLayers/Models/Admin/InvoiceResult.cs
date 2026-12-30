namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Invoice details and related payment information.
/// <para>VI: Hóa đơn và thông tin thanh toán liên quan.</para>
/// </summary>
public sealed record InvoiceResult(Guid Id, string Number, string CustomerName, decimal Amount, string Status, DateOnly DueDate);
