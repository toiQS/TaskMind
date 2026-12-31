using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Features.Services.Auths;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Auths;

/// <summary>Đăng nhập bằng email và mật khẩu.</summary>
public sealed record LoginCommand(string Email, string Password) : IRequest<ServiceResult<LoginStepDto>>;

public sealed partial class LoginHandler : IRequestHandler<LoginCommand, ServiceResult<LoginStepDto>>
{
    public async Task<ServiceResult<LoginStepDto>> Handle(
        LoginCommand command, CancellationToken cancellationToken)
    {
        var email = AuthRules.NormalizeEmail(command.Email);
        if (!AuthRules.IsValidEmail(email) || string.IsNullOrWhiteSpace(command.Password))
            return ServiceResult<LoginStepDto>.Unauthorized(InvalidCredentialsMessage);

        var account = await _dbContext.Accounts
            .SingleOrDefaultAsync(a => a.Profile.Email.ToLower() == email, cancellationToken);
        if (account is null || !AuthRules.PasswordMatches(command.Password, account.Security.PasswordHash))
        {
            _logger.LogWarning("Đăng nhập thất bại, AccountId: {AccountId}.", account?.Id);
            return ServiceResult<LoginStepDto>.Unauthorized(InvalidCredentialsMessage);
        }

        // Chỉ báo trạng thái tài khoản sau khi đã đúng mật khẩu.
        var failure = GetEligibilityFailure(account);
        if (failure is not null)
            return ServiceResult<LoginStepDto>.Forbidden(failure);

        var workspaces = await GetWorkspacesAsync(account, cancellationToken);
        if (workspaces.Count == 1)
        {
            var authentication = await AuthenticateAsync(account, workspaces[0], cancellationToken);
            if (!authentication.IsSuccess)
                return ServiceResult<LoginStepDto>.Error(authentication.Message);

            return ServiceResult<LoginStepDto>.Success(new LoginStepDto
            {
                UserId = account.Id,
                Authentication = authentication.Data
            }, "Đăng nhập thành công.");
        }

        return ServiceResult<LoginStepDto>.Success(new LoginStepDto
        {
            UserId = account.Id,
            RequiresRoleSelection = true,
            AvailableRoles = workspaces.Select(WorkspaceKey.Format).ToArray(),
            SelectionToken = _selectionTokenService.Create(account.Id, workspaces)
        }, "Thông tin đã xác thực. Hãy chọn không gian làm việc để tiếp tục.");
    }
}
