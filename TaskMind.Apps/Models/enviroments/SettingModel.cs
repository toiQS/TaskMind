namespace TaskMind.Apps.Models.enviroments
{
    internal class SettingModel
    {
        public bool IsRememberMe { get; set; }
    }
    public class AuthDataModel
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
