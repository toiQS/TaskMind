using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to create a company collaboration request.</summary>
public sealed record CreateCompanyCollaborationRequestCommand(
    Guid RecipientCompanyId,
    CreateCompanyCollaborationRequest Request)
    : IRequest<ServiceResult<Guid>>;

/// <summary>Handles company collaboration request workflows.</summary>
public sealed partial class CompanyCollaborationRequestHandlers : IRequestHandler<CreateCompanyCollaborationRequestCommand, ServiceResult<Guid>>
{
    /// <summary>Processes the request to create a company collaboration request.</summary>
    public async Task<ServiceResult<Guid>> Handle(
        CreateCompanyCollaborationRequestCommand command,
        CancellationToken ct)
    {
        var actor = await CurrentAccount(ct);
        if (actor is not AdminCompany sender)
            return ServiceResult<Guid>.Forbidden();
        if (!await _db.Companies.AnyAsync(item =>
                item.Id == sender.CompanyId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult<Guid>.Forbidden();
        if (sender.CompanyId == command.RecipientCompanyId)
            return ServiceResult<Guid>.Failure("Không thể gửi yêu cầu hợp tác cho chính công ty.");
        var recipient = await _db.Companies.SingleOrDefaultAsync(item =>
            item.Id == command.RecipientCompanyId &&
            item.IsVerified && item.Status == EntityStatus.Active, ct);
        if (recipient is null) return ServiceResult<Guid>.NotFound("Không tìm thấy công ty nhận yêu cầu.");
        if (!Enum.TryParse<CompanyCollaborationType>(command.Request.Type, true, out var type) ||
            !Enum.IsDefined(type))
            return ServiceResult<Guid>.Failure("Loại yêu cầu hợp tác không hợp lệ.");
        if (type == CompanyCollaborationType.ProjectInvitation)
        {
            if (!command.Request.ProjectId.HasValue ||
                !await _db.Projects.AnyAsync(item =>
                    item.Id == command.Request.ProjectId.Value &&
                    item.OwningEntityId == sender.CompanyId &&
                    item.SourceType == ProjectSourceType.Company &&
                    item.ProjectStatus == ProjectStatus.InProgress, ct))
                return ServiceResult<Guid>.Failure("Lời mời phải liên kết tới dự án đang thực hiện của công ty gửi.");
        }
        else if (command.Request.ProjectId.HasValue)
        {
            return ServiceResult<Guid>.Failure("Yêu cầu bên ngoài không được gắn với dự án nội bộ.");
        }

        var result = CompanyCollaborationRequest.Create(
            sender.CompanyId,
            recipient.Id,
            command.Request.ProjectId,
            type,
            command.Request.Title,
            command.Request.Description);
        if (!result.IsSuccess || result.Data is null)
            return ServiceResult<Guid>.Failure(result.Message);
        _db.CompanyCollaborationRequests.Add(result.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(result.Data.Id, "Đã gửi yêu cầu hợp tác.");
    }
}
