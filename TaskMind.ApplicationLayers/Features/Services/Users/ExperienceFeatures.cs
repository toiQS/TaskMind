using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Services.Users;

/// <summary>Kinh nghiệm chỉ sinh từ hợp đồng lao động nên chỉ có thao tác đọc.</summary>
public sealed record ListPersonalExperiencesQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<ExperienceResult>>>;

public sealed class ListPersonalExperiencesHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    : IRequestHandler<ListPersonalExperiencesQuery, ServiceResult<PageResult<ExperienceResult>>>
{
    public async Task<ServiceResult<PageResult<ExperienceResult>>> Handle(ListPersonalExperiencesQuery query,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<ExperienceResult>>.Unauthorized();

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var source = db.WorkExperiences.AsNoTracking().Where(e => e.UserId == userId);
        var total = await source.CountAsync(ct);
        var items = await source.OrderByDescending(e => e.StartDateUtc)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);

        return ServiceResult<PageResult<ExperienceResult>>.Success(new(
            items.Select(e => new ExperienceResult(e.Id, e.Position, e.CompanyName,
                DateOnly.FromDateTime(e.StartDateUtc),
                e.EndDateUtc is { } end ? DateOnly.FromDateTime(end) : null,
                e.Description)).ToArray(),
            page, size, total));
    }
}
