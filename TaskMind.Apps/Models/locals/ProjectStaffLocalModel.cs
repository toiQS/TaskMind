namespace TaskMind.Apps.Models.locals
{
    public sealed class ProjectStaffLocalModel
    {
        public Guid ProjectId { get; set; }
        public string? StorageType { get; set; }
        public string? StorageRoot { get; set; }
        public string PathDevEnvironment { get; set; } = string.Empty;
        public string PathTestEnvironment { get; set; } = string.Empty;
        public string PathProdEnvironment { get; set; } = string.Empty;
    }
}
