namespace TaskMInd.InfrastructureLayer.Datas;

public enum TrailType { None, Create, Update, Delete }

/// <summary>Nhật ký thay đổi dữ liệu. Là mối quan tâm của hạ tầng nên không nằm trong Domain.</summary>
public sealed class AuditTrail
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UserId { get; set; }
    public TrailType TrailType { get; set; }
    public DateTimeOffset DateUtc { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public string? PrimaryKey { get; set; }
    public Dictionary<string, object?> OldValues { get; set; } = [];
    public Dictionary<string, object?> NewValues { get; set; } = [];
    public List<string> ChangedColumns { get; set; } = [];
}
