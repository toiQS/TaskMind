using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Request to complete login by selecting an available role.</summary>
public sealed record SelectLoginRoleCommand(string SelectionToken, string Role)
    : IRequest<ServiceResult<LoginResultDto>>;

public sealed partial class LoginHandler : IRequestHandler<SelectLoginRoleCommand, ServiceResult<LoginResultDto>>
{
    /// <summary>Processes the request to authenticate credentials or complete role selection.</summary>
    public async Task<ServiceResult<LoginResultDto>> Handle(
        SelectLoginRoleCommand command, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<AccountRole>(command.Role, ignoreCase: true, out var role) ||
            !Enum.IsDefined(role) || role == AccountRole.None ||
            !_selectionTokenService.TryValidate(command.SelectionToken, out var selection) ||
            !selection.Roles.Contains(role))
            return ServiceResult<LoginResultDto>.Unauthorized(
                "Phiên chọn vai trò không hợp lệ hoặc đã hết hạn. Vui lòng đăng nhập lại.");

        var account = await FindAccountForRoleAsync(selection.UserId, role, cancellationToken);
        if (account is null)
            return ServiceResult<LoginResultDto>.Unauthorized(
                "Tài khoản không còn khả dụng với vai trò đã chọn. Vui lòng đăng nhập lại.");

        var eligibilityFailure = await GetEligibilityFailureAsync(account, cancellationToken);
        if (eligibilityFailure is not null)
            return ServiceResult<LoginResultDto>.Forbidden(eligibilityFailure);

        return await AuthenticateAsync(account, cancellationToken);
    }
}
