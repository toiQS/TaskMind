using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Admins;

public sealed class AdminAccountWorkspace
{
    public AdminAccountWorkspace()
    {
        var now = DateTime.UtcNow;
        var pendingUserId = Guid.NewGuid();
        var pausedUserId = Guid.NewGuid();
        var blockedUserId = Guid.NewGuid();
        var restoredUserId = Guid.NewGuid();
        Accounts =
        [
            new(Guid.NewGuid(), "Lê Minh Khang", "khang.le@taskmind.vn", AdminAccountRole.Admin,
                AdminAccountStatus.Active, true, now.AddYears(-2), null, null, null),
            new(Guid.NewGuid(), "Nguyễn Hoàng Yến", "yen.nguyen@saomai.vn", AdminAccountRole.AdminCompany,
                AdminAccountStatus.Active, true, now.AddMonths(-10), "Công ty Sao Mai", Guid.NewGuid(), null),
            new(Guid.NewGuid(), "Trần Minh Phúc", "phuc.tran@school.edu.vn", AdminAccountRole.AdminSchool,
                AdminAccountStatus.Active, true, now.AddMonths(-8), "Trường Công nghệ Số", Guid.NewGuid(), null),
            new(Guid.NewGuid(), "Phạm Quốc Bảo", "bao.pham@saomai.vn", AdminAccountRole.Staff,
                AdminAccountStatus.Active, true, now.AddMonths(-5), "Công ty Sao Mai", Guid.NewGuid(), null),
            new(Guid.NewGuid(), "Võ Ngọc Mai", "mai.vo@school.edu.vn", AdminAccountRole.Teacher,
                AdminAccountStatus.Active, true, now.AddMonths(-4), "Trường Công nghệ Số", Guid.NewGuid(), null),
            new(Guid.NewGuid(), "Đặng Gia Hân", "han.dang@school.edu.vn", AdminAccountRole.Student,
                AdminAccountStatus.Active, true, now.AddMonths(-2), "Trường Công nghệ Số", Guid.NewGuid(), null),
            new(pendingUserId, "Bùi Thanh Tùng", "tung.bui@example.com", AdminAccountRole.User,
                AdminAccountStatus.Active, true, now.AddMonths(-3), null, null, null),
            new(pausedUserId, "Lâm Thảo Vy", "vy.lam@example.com", AdminAccountRole.User,
                AdminAccountStatus.Paused, true, now.AddMonths(-6), null, null, "Tạm khóa theo yêu cầu rà soát."),
            new(blockedUserId, "Đỗ Tuấn Anh", "anh.do@example.com", AdminAccountRole.User,
                AdminAccountStatus.Blocked, true, now.AddMonths(-9), null, null, "Tài khoản bị cấm trong bản xem trước."),
            new(restoredUserId, "Ngô Bảo An", "an.ngo@example.com", AdminAccountRole.User,
                AdminAccountStatus.Active, true, now.AddDays(-20), null, null,
                "Đã khôi phục quyền truy cập sau khi chấp nhận kháng nghị.")
        ];

        Requests =
        [
            CreateAppeal(pausedUserId,
                "Tôi cho rằng tài khoản bị tạm khóa nhầm; xin kiểm tra lại hoạt động gần đây.",
                now.AddHours(-5), AdminAccountRequestStatus.Pending, null),
            CreateAppeal(blockedUserId,
                "Tôi không đồng ý với quyết định cấm tài khoản và xin được giải thích, rà soát lại.",
                now.AddDays(-1), AdminAccountRequestStatus.Pending, null),
            CreateAppeal(restoredUserId,
                "Tài khoản của tôi bị tạm khóa nhầm; xin kiểm tra lại quyết định.",
                now.AddDays(-3), AdminAccountRequestStatus.Approved,
                "Đã rà soát và khôi phục quyền truy cập.", now.AddDays(-2),
                statusAtSubmission: AdminAccountStatus.Paused,
                lastActionReasonAtSubmission: "Tạm khóa để rà soát hoạt động tài khoản.")
        ];
    }

    public ObservableCollection<AdminAccountRecord> Accounts { get; }
    public ObservableCollection<AdminAccountRequest> Requests { get; }

    public AdminAccountRecord? FindAccount(Guid accountId) =>
        Accounts.FirstOrDefault(account => account.Id == accountId);

    public void UpdateAccount(AdminAccountRecord updatedAccount)
    {
        var existingAccount = Accounts.FirstOrDefault(account => account.Id == updatedAccount.Id);
        if (existingAccount is null)
            throw new InvalidOperationException($"Không tìm thấy tài khoản {updatedAccount.Id}.");

        Accounts[Accounts.IndexOf(existingAccount)] = updatedAccount;
    }

    public void UpdateRequest(AdminAccountRequest updatedRequest)
    {
        var existingRequest = Requests.FirstOrDefault(request => request.Id == updatedRequest.Id);
        if (existingRequest is null)
            throw new InvalidOperationException($"Không tìm thấy yêu cầu {updatedRequest.Id}.");

        Requests[Requests.IndexOf(existingRequest)] = updatedRequest;
    }

    private AdminAccountRequest CreateAppeal(
        Guid accountId,
        string reason,
        DateTime submittedAtUtc,
        AdminAccountRequestStatus status,
        string? decisionReason,
        DateTime? decisionAtUtc = null,
        AdminAccountStatus? statusAtSubmission = null,
        string? lastActionReasonAtSubmission = null)
    {
        var account = FindAccount(accountId)
            ?? throw new InvalidOperationException($"Không tìm thấy tài khoản {accountId}.");

        return new AdminAccountRequest(
            Guid.NewGuid(),
            new AccountRequestSubmitter(account.Id, account.DisplayName, account.Email),
            account.Id,
            account.DisplayName,
            account.Email,
            account.Role,
            reason,
            submittedAtUtc,
            status,
            decisionReason)
        {
            AccountStatusAtSubmission = statusAtSubmission ?? account.Status,
            AccountCreatedAtUtc = account.CreatedAtUtc,
            OrganizationAtSubmission = account.Organization,
            LastActionReasonAtSubmission = lastActionReasonAtSubmission ?? account.LastActionReason,
            DecisionAtUtc = decisionAtUtc
        };
    }
}
