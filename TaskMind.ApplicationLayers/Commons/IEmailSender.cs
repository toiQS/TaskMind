namespace TaskMind.ApplicationLayers.Commons;

/// <summary>Gửi email; trả về false nếu gửi không thành công.</summary>
public interface IEmailSender
{
    Task<bool> SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default);
}
