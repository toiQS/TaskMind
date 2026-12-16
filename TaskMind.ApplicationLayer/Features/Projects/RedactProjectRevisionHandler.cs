using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project revision redaction workflow.</summary>
public sealed class RedactProjectRevisionHandler
    : IRequestHandler<RedactProjectRevisionCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public RedactProjectRevisionHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to redact a project revision.</summary>
    public async Task<ServiceResult> Handle(RedactProjectRevisionCommand command, CancellationToken ct)
    {
        var admin = await ProjectRules.GetSystemAdmin(_db, _session, ct);
        if (admin is null) return ServiceResult.Forbidden();
        var revision = await _db.ProjectRevisions.SingleOrDefaultAsync(item =>
            item.Id == command.RevisionId && item.ProjectId == command.ProjectId, ct);
        if (revision is null) return ServiceResult.NotFound("Không tìm thấy revision.");
        var redacted = revision.Redact(admin.Id, command.Request.Reason);
        if (!redacted.IsSuccess) return ServiceResult.Failure(redacted.Message);
        var audit = AuditLog.Record(admin.Id, "ProjectRevisionRedacted", "ProjectRevision", revision.Id);
        if (!audit.IsSuccess || audit.Data is null) return ServiceResult.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(
            "Đã ẩn metadata revision trong TaskMind; các đối tượng gốc trên storage ngoài chưa bị xóa.");
    }
}
