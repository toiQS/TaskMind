namespace TaskMind.ApplicationLayers.Commons;

/// <summary>Không gian làm việc mà người dùng chọn khi đăng nhập.</summary>
public enum WorkspaceKind { Admin, Personal, Company, School }

/// <param name="OrganizationId">Id công ty hoặc trường; null với Admin và Personal.</param>
public sealed record LoginWorkspace(WorkspaceKind Kind, Guid? OrganizationId = null);
