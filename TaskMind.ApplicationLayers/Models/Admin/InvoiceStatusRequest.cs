namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Request to change an invoice status and include an optional note.
/// <para>VI: Yêu cầu thay đổi trạng thái hóa đơn.</para>
/// </summary>
public sealed record InvoiceStatusRequest(string Status, string Note);
