using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Features.Services.Auths;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Auths;

/// <summary>Hoàn tất đăng nhập bằng cách chọn không gian làm việc. Role lấy từ AvailableRoles.</summary>
public sealed record SelectLoginRoleCommand(string SelectionToken, string Role)
    : IRequest<ServiceResult<LoginResultDto>>;

public sealed partial class LoginHandler : IRequestHandler<SelectLoginRoleCommand, ServiceResult<LoginResultDto>>
{
    public async Task<ServiceResult<LoginResultDto>> Handle(
        SelectLoginRoleCommand command, CancellationToken cancellationToken)
    {
        if (!_selectionTokenService.TryValidate(command.SelectionToken, out var selection) ||
            WorkspaceKey.Find(command.Role, selection.Workspaces) is not { } workspace)
            return ServiceResult<LoginResultDto>.Unauthorized(
                "Phiên chọn không gian làm việc không hợp lệ hoặc đã hết hạn. Vui lòng đăng nhập lại.");

        var account = await _dbContext.Accounts
            .SingleOrDefaultAsync(a => a.Id == selection.UserId, cancellationToken);
        if (account is null)
            return ServiceResult<LoginResultDto>.Unauthorized("Tài khoản không còn khả dụng.");

        var failure = GetEligibilityFailure(account);
        if (failure is not null)
            return ServiceResult<LoginResultDto>.Forbidden(failure);

        // Quyền có thể đã bị thu hồi sau khi token được cấp.
        var current = await GetWorkspacesAsync(account, cancellationToken);
        if (!current.Contains(workspace))
        {
            _logger.LogWarning("{AccountId} không còn quyền vào không gian {Workspace}.", account.Id, workspace.Kind);
            return ServiceResult<LoginResultDto>.Forbidden("Bạn không còn quyền vào không gian làm việc này.");
        }

        return await AuthenticateAsync(account, workspace, cancellationToken);
    }
}
