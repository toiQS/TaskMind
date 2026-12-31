using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Users;

public sealed record UpdateCurrentProfileCommand(string? DisplayName, string? Phone, string? Biography,
    string? Location) : IRequest<ServiceResult>;

public sealed record GetPublicUserProfileQuery(Guid UserId) : IRequest<ServiceResult<PublicUserProfileDto>>;

public sealed class UpdateCurrentProfileHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    : IRequestHandler<UpdateCurrentProfileCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(UpdateCurrentProfileCommand command, CancellationToken ct)
    {
        var id = session.GetUserId();
        var account = await db.Accounts.SingleOrDefaultAsync(a => a.Id == id, ct);
        if (account is null || account.Status != EntityStatus.Active)
            return ServiceResult.Unauthorized("Tài khoản không còn khả dụng.");

        // Tên Việt: từ cuối là Tên, phần trước là Họ. Chỉ một từ thì xem là biệt danh.
        var name = command.DisplayName?.Trim();
        string? first = null, last = null, nick = null;
        if (!string.IsNullOrEmpty(name))
        {
            var split = name.LastIndexOf(' ');
            if (split < 0) nick = name;
            else (last, first) = (name[..split].Trim(), name[(split + 1)..]);
        }

        var result = account.Profile.UpdateProfile(first, last, nick, command.Biography, null,
            command.Phone, null, command.Location, null);
        if (!result.IsSuccess) return result;

        await db.SaveChangesAsync(ct);
        return ServiceResult.Success("Cập nhật hồ sơ thành công.");
    }
}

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
