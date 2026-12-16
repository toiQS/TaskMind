using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a query to list company collaboration requests.</summary>
public sealed record ListCompanyCollaborationRequestsQuery(Guid CompanyId)
    : IRequest<ServiceResult<CompanyCollaborationRequestListDto>>;

/// <summary>Handles company collaboration request workflows.</summary>
public sealed partial class CompanyCollaborationRequestHandlers : IRequestHandler<ListCompanyCollaborationRequestsQuery, ServiceResult<CompanyCollaborationRequestListDto>>
{
    /// <summary>Retrieves data for the query to list company collaboration requests.</summary>
    public async Task<ServiceResult<CompanyCollaborationRequestListDto>> Handle(
        ListCompanyCollaborationRequestsQuery query,
        CancellationToken ct)
    {
        var actor = await CurrentAccount(ct);
        if (actor is not AdminCompany admin && actor is not Staff)
            return ServiceResult<CompanyCollaborationRequestListDto>.Forbidden();
        if ((actor is AdminCompany companyAdmin && companyAdmin.CompanyId != query.CompanyId) ||
            (actor is Staff staff &&
             (!staff.IsActive || staff.CompanyId != query.CompanyId)))
            return ServiceResult<CompanyCollaborationRequestListDto>.Forbidden();
        var requests = await _db.CompanyCollaborationRequests.AsNoTracking()
            .Where(item => item.RecipientCompanyId == query.CompanyId)
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToListAsync(ct);
        var senderIds = requests.Select(item => item.SenderCompanyId).Distinct().ToArray();
        var senders = await _db.Companies.AsNoTracking().Where(item => senderIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, ct);
        var items = requests.Select(item => new CompanyCollaborationRequestDto(
            item.Id,
            item.SenderCompanyId,
            senders.TryGetValue(item.SenderCompanyId, out var senderCompany)
                ? senderCompany.CompanyName
                : string.Empty,
            item.RecipientCompanyId,
            item.ProjectId,
            item.Type.ToString(),
            item.Title,
            item.Description,
            item.WorkflowStatus.ToString(),
            item.DecisionReason,
            item.CreatedAtUtc)).ToArray();
        return ServiceResult<CompanyCollaborationRequestListDto>.Success(
            new CompanyCollaborationRequestListDto(items));
    }
}
