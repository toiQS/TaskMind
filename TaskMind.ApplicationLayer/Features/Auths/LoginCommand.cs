using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Request to authenticate credentials or complete role selection.</summary>
public sealed record LoginCommand(string Email, string Password)
    : IRequest<ServiceResult<LoginStepDto>>;

/// <summary>Handles the workflow to authenticate credentials or complete role selection.</summary>
public sealed partial class LoginHandler : IRequestHandler<LoginCommand, ServiceResult<LoginStepDto>>
{
    /// <summary>Processes the request to authenticate credentials or complete role selection.</summary>
    public async Task<ServiceResult<LoginStepDto>> Handle(
        LoginCommand command, CancellationToken cancellationToken)
    {
        if (!AuthRules.IsValidEmail(command.Email) || string.IsNullOrWhiteSpace(command.Password))
            return ServiceResult<LoginStepDto>.Unauthorized(InvalidCredentialsMessage);

        var candidates = await AccountEmailQueries.FindByEmailAsync(
            _dbContext, command.Email, cancellationToken);
        var matchingAccounts = candidates
            .Where(account => AuthRules.PasswordMatches(command.Password, account.Security.PasswordHash))
            .ToList();
        if (matchingAccounts.Count == 0)
            return ServiceResult<LoginStepDto>.Unauthorized(InvalidCredentialsMessage);

        var userIds = matchingAccounts.Select(GetUserId).Distinct().ToArray();
        if (userIds.Length != 1)
            return ServiceResult<LoginStepDto>.Failure(
                "Thông tin đăng nhập khớp với nhiều tài khoản độc lập. Vui lòng liên hệ quản trị viên.");

        var userId = userIds[0];
        var eligibleAccounts = new List<Account>();
        foreach (var account in matchingAccounts)
        {
            if (await IsEligibleAsync(account, cancellationToken))
                eligibleAccounts.Add(account);
        }

        if (eligibleAccounts.Count == 0)
        {
            var failure = await GetEligibilityFailureAsync(matchingAccounts[0], cancellationToken)
                ?? "Tài khoản không đủ điều kiện đăng nhập.";
            return ServiceResult<LoginStepDto>.Forbidden(failure);
        }

        var roleGroups = eligibleAccounts.GroupBy(account => account.Role).ToArray();
        if (roleGroups.Any(group => group.Count() > 1))
            return ServiceResult<LoginStepDto>.Failure(
                "Có nhiều tài khoản đang hoạt động cùng vai trò. Vui lòng liên hệ quản trị viên.");

        if (roleGroups.Length == 1)
        {
            var authentication = await AuthenticateAsync(
                roleGroups[0].Single(), cancellationToken);
            if (!authentication.IsSuccess || authentication.Data is null)
                return ServiceResult<LoginStepDto>.Error(authentication.Message);

            return ServiceResult<LoginStepDto>.Success(new LoginStepDto
            {
                UserId = userId,
                Authentication = authentication.Data
            }, "Đăng nhập thành công.");
        }

        var roles = roleGroups.Select(group => group.Key).ToArray();
        return ServiceResult<LoginStepDto>.Success(new LoginStepDto
        {
            UserId = userId,
            RequiresRoleSelection = true,
            AvailableRoles = roles.Select(role => role.ToString()).ToArray(),
            SelectionToken = _selectionTokenService.Create(userId, roles)
        }, "Thông tin đã xác thực. Hãy chọn vai trò để tiếp tục.");
    }
}
