using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Users;

public sealed class GetPublicUserProfileHandler(IApplicationDbContext db)
    : IRequestHandler<GetPublicUserProfileQuery, ServiceResult<PublicUserProfileDto>>
{
    public async Task<ServiceResult<PublicUserProfileDto>> Handle(GetPublicUserProfileQuery query,
        CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == query.UserId && u.Status == EntityStatus.Active, ct);
        if (user is null) return ServiceResult<PublicUserProfileDto>.NotFound("Không tìm thấy người dùng.");

        var p = user.Profile;
        var fullName = $"{p.LastName} {p.FirstName}".Trim();
        return ServiceResult<PublicUserProfileDto>.Success(new PublicUserProfileDto
        {
            UserId = user.Id,
            FirstName = p.FirstName,
            LastName = p.LastName,
            FullName = fullName.Length > 0 ? fullName : p.NickName,
            NickName = p.NickName,
            ImageUrl = p.ImageUrl,
            Bio = p.Bio
        });
    }
}
