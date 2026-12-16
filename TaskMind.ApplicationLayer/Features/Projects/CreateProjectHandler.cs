using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project creation workflow.</summary>
public sealed class CreateProjectHandler : IRequestHandler<CreateProjectCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public CreateProjectHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to create a project.</summary>
    public async Task<ServiceResult<Guid>> Handle(CreateProjectCommand command, CancellationToken ct)
    {
        if (!ProjectRules.TryEnum(command.Request.SourceType, out ProjectSourceType? source) || !source.HasValue)
            return ServiceResult<Guid>.Failure("Nguồn dự án không hợp lệ.");
        var owner = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (owner is null) return ServiceResult<Guid>.Forbidden();
        if (!await ProjectRules.CanCreate(_db, owner, source.Value, command.Request.OwningEntityId, ct))
            return ServiceResult<Guid>.Forbidden("Tài khoản hiện tại không được phép tạo dự án thuộc nguồn đã chọn.");
        var project = Project.Create(
            command.Request.Title,
            command.Request.Description,
            source.Value,
            owner.Id,
            command.Request.OwningEntityId,
            command.Request.IsExchangeProject);
        if (!project.IsSuccess || project.Data is null)
            return ServiceResult<Guid>.Failure(project.Message);
        _db.Projects.Add(project.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(project.Data.Id, "Đã tạo dự án.");
    }
}
