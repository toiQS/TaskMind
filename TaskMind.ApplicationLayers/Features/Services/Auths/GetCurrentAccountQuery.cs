using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Auths;

public sealed record GetCurrentAccountQuery(Guid AccountId) : IRequest<ServiceResult<CurrentAccountDto>>;

public sealed class GetCurrentAccountHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    : IRequestHandler<GetCurrentAccountQuery, ServiceResult<CurrentAccountDto>>
{
    public async Task<ServiceResult<CurrentAccountDto>> Handle(GetCurrentAccountQuery query, CancellationToken ct)
    {
        var account = await db.Accounts.AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == query.AccountId, ct);
        if (account is null || account.Status != EntityStatus.Active)
            return ServiceResult<CurrentAccountDto>.Unauthorized("Tài khoản không còn khả dụng.");

        var profile = account.Profile;
        var fullName = $"{profile.LastName} {profile.FirstName}".Trim();
        return ServiceResult<CurrentAccountDto>.Success(new CurrentAccountDto
        {
            AccountId = account.Id,
            Email = profile.Email,
            FirstName = profile.FirstName,
            LastName = profile.LastName,
            FullName = fullName.Length > 0 ? fullName : profile.NickName,
            Role = session.GetWorkspace()?.Kind.ToString() ?? string.Empty,
            IsVerified = account.IsVerified,
            NickName = profile.NickName,
            ImageUrl = profile.ImageUrl,
            Bio = profile.Bio,
            PhoneNumber = profile.PhoneNumber,
            Address = new ProfileAddressDto
            {
                Street = profile.Address?.Street ?? string.Empty,
                City = profile.Address?.City ?? string.Empty,
                Country = profile.Address?.Country ?? string.Empty
            }
        });
    }
}
