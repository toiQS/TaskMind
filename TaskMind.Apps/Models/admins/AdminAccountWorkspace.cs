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
        var verifiedUserId = Guid.NewGuid();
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
            new(verifiedUserId, "Ngô Bảo An", "an.ngo@example.com", AdminAccountRole.User,
                AdminAccountStatus.Active, false, now.AddDays(-2), null, null, null)
        ];

        Requests =
        [
            new(Guid.NewGuid(), verifiedUserId, "Ngô Bảo An", "an.ngo@example.com", AdminAccountRole.User,
                AdminAccountRequestKind.Verification,
                "Đề nghị xác minh tài khoản sau khi bổ sung thông tin hồ sơ.",
                now.AddHours(-2), AdminAccountRequestStatus.Pending, null),
            new(Guid.NewGuid(), pausedUserId, "Lâm Thảo Vy", "vy.lam@example.com", AdminAccountRole.User,
                AdminAccountRequestKind.AccessAppeal,
                "Đề nghị xem xét mở lại tài khoản đang ở trạng thái Paused.",
                now.AddHours(-5), AdminAccountRequestStatus.Pending, null),
            new(Guid.NewGuid(), blockedUserId, "Đỗ Tuấn Anh", "anh.do@example.com", AdminAccountRole.User,
                AdminAccountRequestKind.AccessAppeal,
                "Gửi kháng nghị đối với trạng thái Blocked và đề nghị rà soát lại.",
                now.AddDays(-1), AdminAccountRequestStatus.Pending, null),
            new(Guid.NewGuid(), pendingUserId, "Bùi Thanh Tùng", "tung.bui@example.com", AdminAccountRole.User,
                AdminAccountRequestKind.Verification,
                "Yêu cầu xác minh đã được xử lý trước đó.",
                now.AddDays(-3), AdminAccountRequestStatus.Approved, "Hồ sơ đã được rà soát.")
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
}
