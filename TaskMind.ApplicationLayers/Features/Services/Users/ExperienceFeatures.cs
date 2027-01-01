using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ExperienceGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Users;

/// <summary>Kinh nghiệm chỉ sinh từ hợp đồng lao động nên chỉ có thao tác đọc.</summary>
public sealed record ListPersonalExperiencesQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<ExperienceResult>>>;
public sealed record AddPersonalExperienceCommand(ExperienceRequest Request)
    : IRequest<ServiceResult<ExperienceResult>>;
public sealed record UpdatePersonalExperienceCommand(Guid ExperienceId, ExperienceRequest Request)
    : IRequest<ServiceResult<ExperienceResult>>;
public sealed record DeletePersonalExperienceCommand(Guid ExperienceId) : IRequest<ServiceResult>;

public sealed class ListPersonalExperiencesHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    : IRequestHandler<ListPersonalExperiencesQuery, ServiceResult<PageResult<ExperienceResult>>>,
      IRequestHandler<AddPersonalExperienceCommand, ServiceResult<ExperienceResult>>,
      IRequestHandler<UpdatePersonalExperienceCommand, ServiceResult<ExperienceResult>>,
      IRequestHandler<DeletePersonalExperienceCommand, ServiceResult>
{
    public async Task<ServiceResult<PageResult<ExperienceResult>>> Handle(ListPersonalExperiencesQuery query,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<ExperienceResult>>.Unauthorized();

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var employment = await db.WorkExperiences.AsNoTracking().Where(e => e.UserId == userId)
            .Select(e => new ExperienceResult(e.Id, e.Position, e.CompanyName,
                DateOnly.FromDateTime(e.StartDateUtc),
                e.EndDateUtc.HasValue ? DateOnly.FromDateTime(e.EndDateUtc.Value) : null,
                e.Description))
            .ToListAsync(ct);
        var personal = await db.PersonalExperiences.AsNoTracking()
            .Where(e => e.UserId == userId && e.Status == EntityStatus.Active)
            .Select(e => new ExperienceResult(
                e.Id, e.Title, e.Organization, e.StartedOn, e.EndedOn, e.Description))
            .ToListAsync(ct);
        var combined = employment.Concat(personal)
            .OrderByDescending(e => e.StartedOn)
            .ThenBy(e => e.Title)
            .ToArray();

        return ServiceResult<PageResult<ExperienceResult>>.Success(new(
            combined.Skip((page - 1) * size).Take(size).ToArray(),
            page, size, combined.Length));
    }

    public async Task<ServiceResult<ExperienceResult>> Handle(
        AddPersonalExperienceCommand command,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<ExperienceResult>.Unauthorized();
        if (!await db.Users.AnyAsync(u => u.Id == userId && u.Status == EntityStatus.Active, ct))
            return ServiceResult<ExperienceResult>.Forbidden("Chỉ người dùng đang hoạt động mới có thể thêm kinh nghiệm.");

        var created = PersonalExperience.Create(userId, command.Request.Title,
            command.Request.Organization, command.Request.StartedOn,
            command.Request.EndedOn, command.Request.Description);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<ExperienceResult>.Failure(created.Message);

        db.PersonalExperiences.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ExperienceResult>.Success(ToResult(created.Data), "Thêm kinh nghiệm thành công.");
    }

    public async Task<ServiceResult<ExperienceResult>> Handle(
        UpdatePersonalExperienceCommand command,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<ExperienceResult>.Unauthorized();
        var experience = await db.PersonalExperiences.SingleOrDefaultAsync(
            e => e.Id == command.ExperienceId && e.UserId == userId &&
                 e.Status == EntityStatus.Active, ct);
        if (experience is null)
            return ServiceResult<ExperienceResult>.NotFound("Không tìm thấy kinh nghiệm cá nhân.");

        var updated = experience.Update(command.Request.Title, command.Request.Organization,
            command.Request.StartedOn, command.Request.EndedOn, command.Request.Description);
        if (!updated.IsSuccess)
            return ServiceResult<ExperienceResult>.Failure(updated.Message);

        await db.SaveChangesAsync(ct);
        return ServiceResult<ExperienceResult>.Success(ToResult(experience), updated.Message);
    }

    public async Task<ServiceResult> Handle(DeletePersonalExperienceCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult.Unauthorized();
        var experience = await db.PersonalExperiences.SingleOrDefaultAsync(
            e => e.Id == command.ExperienceId && e.UserId == userId, ct);
        if (experience is null)
            return ServiceResult.NotFound("Không tìm thấy kinh nghiệm cá nhân.");

        var deleted = experience.UpdateStatus(EntityStatus.Deleted);
        if (!deleted.IsSuccess) return deleted;
        await db.SaveChangesAsync(ct);
        return ServiceResult.Success("Xóa kinh nghiệm thành công.");
    }

    private static ExperienceResult ToResult(PersonalExperience experience) =>
        new(experience.Id, experience.Title, experience.Organization,
            experience.StartedOn, experience.EndedOn, experience.Description);
}
