using System.Reflection;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class AuthFlowTests
{
    [TestMethod]
    [DataRow("invalid")]
    [DataRow("")]
    [DataRow("  ")]
    public async Task Login_WithInvalidEmail_ReturnsUnauthorized(string email)
    {
        var handler = CreateLoginHandler();

        var result = await handler.Handle(
            new LoginCommand(email, "ValidPassword123"),
            CancellationToken.None);

        Assert.IsTrue(result.IsUnauthorized);
        Assert.AreEqual("Email hoặc mật khẩu không chính xác.", result.Message);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public async Task Login_WithInvalidPassword_ReturnsUnauthorized(string password)
    {
        var handler = CreateLoginHandler();

        var result = await handler.Handle(
            new LoginCommand("user@example.com", password),
            CancellationToken.None);

        Assert.IsTrue(result.IsUnauthorized);
        Assert.AreEqual("Email hoặc mật khẩu không chính xác.", result.Message);
    }

    [TestMethod]
    [DataRow("invalid")]
    [DataRow("")]
    public async Task Register_WithInvalidEmail_ReturnsFailure(string email)
    {
        var handler = CreateRegisterHandler();

        var result = await handler.Handle(
            new RegisterCommand(email, "ValidPassword123", "123456789012"),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        Assert.AreEqual("Email không hợp lệ.", result.Message);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("1234567")]
    public async Task Register_WithInvalidPassword_ReturnsFailure(string password)
    {
        var handler = CreateRegisterHandler();

        var result = await handler.Handle(
            new RegisterCommand("user@example.com", password, "123456789012"),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        Assert.AreEqual(
            "Mật khẩu phải có ít nhất 8 ký tự và tối đa 72 byte UTF-8.",
            result.Message);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("123")]
    [DataRow("12345678901A")]
    [DataRow("１２３４５６７８９０１２")]
    public async Task Register_WithInvalidCitizenId_ReturnsFailure(string citizenId)
    {
        var handler = CreateRegisterHandler();

        var result = await handler.Handle(
            new RegisterCommand("user@example.com", "ValidPassword123", citizenId),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        Assert.AreEqual(
            "Mã số định danh phải gồm đúng 12 chữ số ASCII. Định dạng này chưa xác minh danh tính.",
            result.Message);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")]
    public async Task Refresh_WithInvalidToken_ReturnsUnauthorized(string refreshToken)
    {
        var handler = new RefreshTokensHandler(
            CreateDbContext(),
            new StubAuthenticationTokenService());

        var result = await handler.Handle(
            new RefreshTokensCommand(refreshToken),
            CancellationToken.None);

        Assert.IsTrue(result.IsUnauthorized);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("invalid-email")]
    [DataRow("user@example.com")]
    public async Task ConfirmPasswordReset_WithInvalidEmail_ReturnsFailure(string email)
    {
        var handler = new ConfirmPasswordResetHandler(
            CreateDbContext(),
            new StubAuthenticationTokenService());
        var effectiveEmail = email == "user@example.com" ? "invalid-email" : email;

        var result = await handler.Handle(
            new ConfirmPasswordResetCommand(effectiveEmail, "valid-token", "NewPassword123"),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        Assert.AreEqual("Yêu cầu đặt lại mật khẩu không hợp lệ.", result.Message);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")]
    public async Task ConfirmPasswordReset_WithInvalidToken_ReturnsFailure(string token)
    {
        var handler = new ConfirmPasswordResetHandler(
            CreateDbContext(),
            new StubAuthenticationTokenService());

        var result = await handler.Handle(
            new ConfirmPasswordResetCommand("user@example.com", token, "NewPassword123"),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("1234567")]
    [DataRow("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")]
    public async Task ConfirmPasswordReset_WithInvalidPassword_ReturnsFailure(string password)
    {
        var handler = new ConfirmPasswordResetHandler(
            CreateDbContext(),
            new StubAuthenticationTokenService());

        var result = await handler.Handle(
            new ConfirmPasswordResetCommand("user@example.com", "valid-token", password),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        Assert.AreEqual(
            "Mật khẩu phải có ít nhất 8 ký tự và tối đa 72 byte UTF-8.",
            result.Message);
    }

    [TestMethod]
    [DataRow("invalid-email")]
    [DataRow("")]
    public async Task RequestPasswordReset_WithInvalidEmail_ReturnsFailure(string email)
    {
        var handler = new RequestPasswordResetHandler(
            CreateDbContext(),
            new StubAuthenticationTokenService(),
            new StubEmailSender(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<RequestPasswordResetHandler>.Instance);

        var result = await handler.Handle(
            new RequestPasswordResetCommand(email),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        Assert.AreEqual("Thông tin yêu cầu đặt lại mật khẩu không hợp lệ.", result.Message);
    }

    [TestMethod]
    public async Task RequestPasswordReset_WithUndefinedRole_ReturnsFailure()
    {
        var handler = new RequestPasswordResetHandler(
            CreateDbContext(),
            new StubAuthenticationTokenService(),
            new StubEmailSender(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<RequestPasswordResetHandler>.Instance);

        var result = await handler.Handle(
            new RequestPasswordResetCommand(
                "user@example.com",
                (AccountRole)999),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        Assert.AreEqual("Thông tin yêu cầu đặt lại mật khẩu không hợp lệ.", result.Message);
    }

    [TestMethod]
    public async Task RequestPasswordReset_WithEmptyAccountId_ReturnsFailure()
    {
        var handler = new RequestPasswordResetHandler(
            CreateDbContext(),
            new StubAuthenticationTokenService(),
            new StubEmailSender(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<RequestPasswordResetHandler>.Instance);

        var result = await handler.Handle(
            new RequestPasswordResetCommand(
                "user@example.com",
                AccountId: Guid.Empty),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
    }

    [TestMethod]
    public void User_Create_WithValidCredentials_ReturnsVerifiedFalseUser()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("ValidPassword123", workFactor: 4);

        var result = User.CreateUser("123456789012", "user@example.com", hash);

        Assert.IsTrue(result.IsSuccess);
        Assert.IsFalse(result.Data.IsVerified);
        Assert.AreEqual(AccountRole.User, result.Data.Role);
        Assert.AreEqual("user@example.com", result.Data.Profile.Email);
    }

    [TestMethod]
    public void Account_Verify_Twice_ReturnsFailureOnSecondCall()
    {
        var user = User.CreateUser(
            "123456789012",
            "user@example.com",
            BCrypt.Net.BCrypt.HashPassword("ValidPassword123", workFactor: 4)).Data;

        Assert.IsTrue(user.Verify().IsSuccess);
        Assert.IsTrue(user.IsVerified);
        Assert.IsFalse(user.Verify().IsSuccess);
    }

    [TestMethod]
    public void Security_EmailVerificationToken_CanBeIssuedAndConsumed()
    {
        var user = CreateUser();
        var hash = "email-verification-hash";

        var issue = user.Security.IssueEmailVerificationToken(
            hash,
            DateTime.UtcNow.AddHours(1));
        var consume = user.Security.ConsumeEmailVerificationToken(
            hash,
            DateTime.UtcNow);

        Assert.IsTrue(issue.IsSuccess);
        Assert.IsTrue(consume.IsSuccess);
        Assert.AreEqual(string.Empty, user.Security.EmailVerificationTokenHash);
    }

    [TestMethod]
    public void Security_PasswordResetToken_CannotBeConsumedWithWrongToken()
    {
        var user = CreateUser();
        user.Security.IssuePasswordResetToken(
            "correct-hash",
            DateTime.UtcNow.AddMinutes(30));

        var result = user.Security.ConsumePasswordResetToken(
            "wrong-hash",
            DateTime.UtcNow);

        Assert.IsFalse(result.IsSuccess);
    }

    [TestMethod]
    public void Security_RotateRefreshToken_SetsValidUnrevokedState()
    {
        var user = CreateUser();

        var result = user.Security.RotateRefreshToken(
            "refresh-hash",
            DateTime.UtcNow.AddHours(1));

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("refresh-hash", user.Security.RefreshTokenHash);
        Assert.IsFalse(user.Security.IsRevoked);
        Assert.IsFalse(user.Security.IsRefreshTokenExpired);
    }

    [TestMethod]
    public void Security_UpdatePassword_ClearsRefreshAndResetTokens()
    {
        var user = CreateUser();
        user.Security.RotateRefreshToken("refresh-hash", DateTime.UtcNow.AddHours(1));
        user.Security.IssuePasswordResetToken("reset-hash", DateTime.UtcNow.AddMinutes(30));

        var result = user.Security.UpdatePassword("new-password-hash");

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("new-password-hash", user.Security.PasswordHash);
        Assert.AreEqual(string.Empty, user.Security.RefreshTokenHash);
        Assert.AreEqual(string.Empty, user.Security.PasswordResetTokenHash);
        Assert.IsTrue(user.Security.IsRevoked);
    }

    [TestMethod]
    public async Task SelectLoginRole_WithInvalidSelection_ReturnsUnauthorized()
    {
        var handler = CreateLoginHandler(selectionTokenService: new StubLoginSelectionTokenService(false));

        var result = await handler.Handle(
            new SelectLoginRoleCommand("invalid-selection", "User"),
            CancellationToken.None);

        Assert.IsTrue(result.IsUnauthorized);
        Assert.AreEqual(
            "Phiên chọn vai trò không hợp lệ hoặc đã hết hạn. Vui lòng đăng nhập lại.",
            result.Message);
    }

    private static LoginHandler CreateLoginHandler(
        ILoginSelectionTokenService? selectionTokenService = null) =>
        new(
            CreateDbContext(),
            new StubAuthenticationTokenService(),
            selectionTokenService ?? new StubLoginSelectionTokenService());

    private static RegisterHandler CreateRegisterHandler() =>
        new(
            CreateDbContext(),
            new StubAuthenticationTokenService(),
            new StubEmailSender());

    private static User CreateUser() =>
        User.CreateUser(
            "123456789012",
            "user@example.com",
            BCrypt.Net.BCrypt.HashPassword("ValidPassword123", workFactor: 4)).Data;

    private static IApplicationDbContext CreateDbContext() =>
        DispatchProxy.Create<IApplicationDbContext, StubDbContextProxy>();

    private class StubDbContextProxy : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.ReturnType == typeof(Task))
                return Task.CompletedTask;
            if (targetMethod?.ReturnType.IsGenericType == true &&
                targetMethod.ReturnType.GetGenericTypeDefinition() == typeof(Task<>))
            {
                var resultType = targetMethod.ReturnType.GetGenericArguments()[0];
                return Task.FromResult(resultType.IsValueType ? Activator.CreateInstance(resultType) : null);
            }
            return targetMethod?.ReturnType.IsValueType == true
                ? Activator.CreateInstance(targetMethod.ReturnType)
                : null;
        }
    }

    private sealed class StubAuthenticationTokenService : IAuthenticationTokenService
    {
        public AuthenticationTokenPair CreateTokenPair(
            Guid accountId,
            string email,
            AccountRole role) =>
            new(
                "access-token",
                DateTimeOffset.UtcNow.AddMinutes(15),
                "refresh-token",
                DateTimeOffset.UtcNow.AddDays(7));

        public string CreateOpaqueToken() => "opaque-token";

        public string HashToken(string token) => $"hash:{token}";
    }

    private sealed class StubEmailSender : IEmailSender
    {
        public Task<bool> SendAsync(
            string to,
            string subject,
            string htmlBody,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
    }

    private sealed class StubLoginSelectionTokenService(bool isValid = true)
        : ILoginSelectionTokenService
    {
        public string Create(Guid userId, IReadOnlyCollection<AccountRole> roles) =>
            "selection-token";

        public bool TryValidate(string token, out LoginSelection selection)
        {
            selection = new LoginSelection(Guid.NewGuid(), new[] { AccountRole.User });
            return isValid;
        }
    }
}
