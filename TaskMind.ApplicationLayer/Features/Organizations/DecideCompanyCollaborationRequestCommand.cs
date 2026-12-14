using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to decide a company collaboration request.</summary>
public sealed record DecideCompanyCollaborationRequestCommand(
    Guid CompanyId,
    Guid RequestId,
    DecideCompanyCollaborationRequest Request)
    : IRequest<ServiceResult>;

/// <summary>Handles company collaboration request workflows.</summary>
public sealed partial class CompanyCollaborationRequestHandlers : IRequestHandler<DecideCompanyCollaborationRequestCommand, ServiceResult>
{
    /// <summary>Processes the request to decide company collaboration request.</summary>
    public async Task<ServiceResult> Handle(
        DecideCompanyCollaborationRequestCommand command,
        CancellationToken ct)
    {
        if (!Enum.TryParse<CompanyCollaborationStatus>(command.Request.Status, true, out var status) ||
            status is not (CompanyCollaborationStatus.Accepted or CompanyCollaborationStatus.Rejected))
            return ServiceResult.Failure("Quyết định yêu cầu hợp tác không hợp lệ.");
        var actor = await CurrentAccount(ct);
        if (actor is not AdminCompany admin || admin.CompanyId != command.CompanyId)
            return ServiceResult.Forbidden();
        if (!await _db.Companies.AnyAsync(item =>
                item.Id == command.CompanyId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden();
        var request = await _db.CompanyCollaborationRequests.SingleOrDefaultAsync(item =>
            item.Id == command.RequestId && item.RecipientCompanyId == command.CompanyId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu hợp tác.");
        var result = request.Decide(status, command.Request.Reason);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(status == CompanyCollaborationStatus.Accepted
            ? "Đã chấp nhận yêu cầu hợp tác."
            : "Đã từ chối yêu cầu hợp tác.");
    }
}
