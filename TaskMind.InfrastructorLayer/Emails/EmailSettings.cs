// Infrastructor Layer/TaskMind.Infrastructor.Applications/Emails/EmailSettings.cs
namespace TaskMind.InfrastructorLayer.Emails
{
    /// <summary>Bind từ appsettings.json, section "Mail".</summary>
    public class EmailSettings
    {
        public string From { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string SmtpHost { get; set; } = string.Empty;
        public int SmtpPort { get; set; } = 587;
        public string FromName { get; set; } = "TaskMind";
    }
}