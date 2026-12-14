// Application Layer/TaskMind.Application.Commons/IEmailSender.cs
namespace TaskMind.ApplicationLayer.Commons
{
    /// <summary>Trừu tượng hoá kênh gửi email, để Application layer không phụ thuộc SMTP/3rd-party cụ thể.</summary>
    public interface IEmailSender
    {
        /// <summary>Gửi email với nội dung HTML đến người nhận được chỉ định.</summary>
        Task<bool> SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default);
    }
}