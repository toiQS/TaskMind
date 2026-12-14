using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Handles the workflow to list the signed-in user's skill level-up requests.</summary>
public sealed class ListMySkillLevelUpRequestsHandler :
    IRequestHandler<ListMySkillLevelUpRequestsQuery, ServiceResult<PersonalSkillLevelUpRequestsDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public ListMySkillLevelUpRequestsHandler(
        IApplicationDbContext dbContext,
        ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Processes the request to list the signed-in user's skill level-up requests.</summary>
    public async Task<ServiceResult<PersonalSkillLevelUpRequestsDto>> Handle(
        ListMySkillLevelUpRequestsQuery query,
        CancellationToken cancellationToken)
    {
        if (!PersonalQueryRules.TryGetPaging(query.Page, query.PageSize, out var skip, out var error))
            return ServiceResult<PersonalSkillLevelUpRequestsDto>.Failure(error);

        SkillLevelUpRequestStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse(query.Status.Trim(), ignoreCase: true, out SkillLevelUpRequestStatus parsed) ||
                !Enum.IsDefined(parsed) ||
                !string.Equals(Enum.GetName(parsed), query.Status.Trim(), StringComparison.OrdinalIgnoreCase))
                return ServiceResult<PersonalSkillLevelUpRequestsDto>.Failure(
                    "Trạng thái yêu cầu nâng kỹ năng không hợp lệ.");
            status = parsed;
        }

        var accountResult = await PersonalAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<PersonalSkillLevelUpRequestsDto>.Forbidden(accountResult.Message);

        var requests = _dbContext.SkillLevelUpRequests.AsNoTracking()
            .Where(item => item.UserId == accountResult.Data.UserId);
        if (status.HasValue)
            requests = requests.Where(item => item.RequestStatus == status.Value);

        var totalCount = await requests.CountAsync(cancellationToken);
        var requestRows = await requests
            .OrderByDescending(item => item.CreateAt)
            .ThenBy(item => item.Id)
            .Skip(skip)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        var skillIds = requestRows.Select(item => item.SkillId).Distinct().ToArray();
        var skillNames = await _dbContext.Skills.AsNoTracking()
            .Where(skill => skillIds.Contains(skill.Id))
            .ToDictionaryAsync(skill => skill.Id, skill => skill.SkillName, cancellationToken);
        var items = requestRows.Select(item => MapSkillLevelUpRequest(item, skillNames)).ToArray();

        return ServiceResult<PersonalSkillLevelUpRequestsDto>.Success(new PersonalSkillLevelUpRequestsDto
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        });
    }

    internal static PersonalSkillLevelUpRequestDto MapSkillLevelUpRequest(
        SkillLevelUpRequest request,
        IReadOnlyDictionary<Guid, string> skillNames) => new()
        {
            Id = request.Id,
            SkillId = request.SkillId,
            SkillName = skillNames.GetValueOrDefault(request.SkillId, string.Empty),
            CurrentLevel = request.CurrentLevel.ToString(),
            ApproverAccountId = request.ApproverAccountId,
            RequestType = request.RequestType.ToString(),
            SubmissionId = request.SubmissionId,
            Status = request.RequestStatus.ToString(),
            RejectionReason = request.RejectionReason
        };
}
