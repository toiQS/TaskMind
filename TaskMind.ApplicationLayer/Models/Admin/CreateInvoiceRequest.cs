namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Creates a subscription invoice for an organization and billing period.
/// <para>VI: Tạo hóa đơn đăng ký cho tổ chức và chu kỳ thanh toán.</para>
/// </summary>
public sealed record CreateInvoiceRequest(
    decimal Amount,
    string Currency,
    string BillingPeriod,
    DateOnly DueDate,
    string Description);
