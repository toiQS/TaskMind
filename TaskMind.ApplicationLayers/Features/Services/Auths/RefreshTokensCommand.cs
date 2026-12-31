using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Features.Services.Auths;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Auths;

/// <summary>Đổi refresh token lấy cặp token mới. Token cũ hết hiệu lực ngay.</summary>
public sealed record RefreshTokensCommand(string RefreshToken) : IRequest<ServiceResult<LoginResultDto>>;

public sealed partial class LoginHandler : IRequestHandler<RefreshTokensCommand, ServiceResult<LoginResultDto>>
{
    public async Task<ServiceResult<LoginResultDto>> Handle(
        RefreshTokensCommand command, CancellationToken cancellationToken)
    {
        const string invalid = "Phiên đăng nhập không hợp lệ hoặc đã hết hạn.";
        var token = command.RefreshToken?.Trim();
        if (string.IsNullOrEmpty(token))
            return ServiceResult<LoginResultDto>.Unauthorized(invalid);

        var hash = _tokenService.HashToken(token);
        var account = await _dbContext.Accounts
            .SingleOrDefaultAsync(a => a.Security.RefreshTokenHash == hash, cancellationToken);
        if (account is null || account.Security.IsRevoked || account.Security.IsRefreshTokenExpired)
            return ServiceResult<LoginResultDto>.Unauthorized(invalid);

        var failure = GetEligibilityFailure(account);
        if (failure is not null)
            return ServiceResult<LoginResultDto>.Forbidden(failure);

        // Token có dạng "{workspace}.{ngẫu nhiên}"; đã khớp hash nên phần workspace không bị sửa.
        var workspaces = await GetWorkspacesAsync(account, cancellationToken);
        var workspace = WorkspaceKey.Find(token.Split('.')[0], workspaces);
        return workspace is null
            ? ServiceResult<LoginResultDto>.Forbidden("Bạn không còn quyền vào không gian làm việc này.")
            : await AuthenticateAsync(account, workspace, cancellationToken);
    }
}
