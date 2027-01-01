using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Users;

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
