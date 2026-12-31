using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Services.Auths;

/// <summary>Thu hồi refresh token. AccountId phải lấy từ phiên hiện tại, không nhận từ client.</summary>
public sealed record LogoutCommand(Guid AccountId) : IRequest<ServiceResult>;

public sealed class LogoutHandler(IApplicationDbContext dbContext, ILogger<LogoutHandler> logger)
    : IRequestHandler<LogoutCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(LogoutCommand command, CancellationToken cancellationToken)
    {
        var account = await dbContext.Accounts
            .SingleOrDefaultAsync(a => a.Id == command.AccountId, cancellationToken);
        if (account is null)
            return ServiceResult.NotFound("Không tìm thấy tài khoản.");

        account.Security.RevokeRefreshToken();
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            logger.LogWarning(ex, "Xung đột khi đăng xuất {AccountId}.", command.AccountId);
            return ServiceResult.Error("Phiên đăng nhập vừa được cập nhật. Vui lòng thử lại.");
        }

        return ServiceResult.Success("Đăng xuất thành công.");
    }
}
