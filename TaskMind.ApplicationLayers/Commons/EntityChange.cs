namespace TaskMind.ApplicationLayers.Commons;

/// <summary>Version null: có thay đổi bên trong, client tự tải lại.</summary>
public sealed record EntityChange(string Type, Guid Id, long? Version);