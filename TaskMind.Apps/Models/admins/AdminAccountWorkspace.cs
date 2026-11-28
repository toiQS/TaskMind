using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Admins;

public sealed class AdminAccountWorkspace
{
    public AdminAccountWorkspace()
    {
        var now = DateTime.UtcNow;
        Accounts =
        [
            new("ADM-001", "Lê Minh Khang", "khang.le@taskmind.vn", AdminAccountRole.Admin,
                AdminAccountStatus.Active, true, now.AddYears(-2), null, null, null),
            new("AC-014", "Nguyễn Hoàng Yến", "yen.nguyen@saomai.vn", AdminAccountRole.AdminCompany,
                AdminAccountStatus.Active, true, now.AddMonths(-10), "Công ty Sao Mai", "US-014", null),
            new("AS-009", "Trần Minh Phúc", "phuc.tran@school.edu.vn", AdminAccountRole.AdminSchool,
                AdminAccountStatus.Active, true, now.AddMonths(-8), "Trường Công nghệ Số", "US-009", null),
            new("ST-102", "Phạm Quốc Bảo", "bao.pham@saomai.vn", AdminAccountRole.Staff,
                AdminAccountStatus.Active, true, now.AddMonths(-5), "Công ty Sao Mai", "US-102", null),
            new("TC-081", "Võ Ngọc Mai", "mai.vo@school.edu.vn", AdminAccountRole.Teacher,
                AdminAccountStatus.Active, true, now.AddMonths(-4), "Trường Công nghệ Số", "US-081", null),
            new("SD-205", "Đặng Gia Hân", "han.dang@school.edu.vn", AdminAccountRole.Student,
                AdminAccountStatus.Active, true, now.AddMonths(-2), "Trường Công nghệ Số", "US-205", null),
            new("US-301", "Bùi Thanh Tùng", "tung.bui@example.com", AdminAccountRole.User,
                AdminAccountStatus.Active, true, now.AddMonths(-3), null, null, null),
            new("US-302", "Lâm Thảo Vy", "vy.lam@example.com", AdminAccountRole.User,
                AdminAccountStatus.Paused, true, now.AddMonths(-6), null, null, "Tạm khóa theo yêu cầu rà soát."),
            new("US-303", "Đỗ Tuấn Anh", "anh.do@example.com", AdminAccountRole.User,
                AdminAccountStatus.Blocked, true, now.AddMonths(-9), null, null, "Tài khoản bị cấm trong bản xem trước."),
            new("US-304", "Ngô Bảo An", "an.ngo@example.com", AdminAccountRole.User,
                AdminAccountStatus.Active, false, now.AddDays(-2), null, null, null)
        ];

        Requests =
        [
            new("REQ-001", "US-304", "Ngô Bảo An", "an.ngo@example.com", AdminAccountRole.User,
                AdminAccountRequestKind.Verification,
                "Đề nghị xác minh tài khoản sau khi bổ sung thông tin hồ sơ.",
                now.AddHours(-2), AdminAccountRequestStatus.Pending, null),
            new("REQ-002", "US-302", "Lâm Thảo Vy", "vy.lam@example.com", AdminAccountRole.User,
                AdminAccountRequestKind.AccessAppeal,
                "Đề nghị xem xét mở lại tài khoản đang ở trạng thái Paused.",
                now.AddHours(-5), AdminAccountRequestStatus.Pending, null),
            new("REQ-003", "US-303", "Đỗ Tuấn Anh", "anh.do@example.com", AdminAccountRole.User,
                AdminAccountRequestKind.AccessAppeal,
                "Gửi kháng nghị đối với trạng thái Blocked và đề nghị rà soát lại.",
                now.AddDays(-1), AdminAccountRequestStatus.Pending, null),
            new("REQ-004", "US-301", "Bùi Thanh Tùng", "tung.bui@example.com", AdminAccountRole.User,
                AdminAccountRequestKind.Verification,
                "Yêu cầu xác minh đã được xử lý trước đó.",
                now.AddDays(-3), AdminAccountRequestStatus.Approved, "Hồ sơ đã được rà soát.")
        ];
    }

    public ObservableCollection<AdminAccountRecord> Accounts { get; }
    public ObservableCollection<AdminAccountRequest> Requests { get; }

    public AdminAccountRecord? FindAccount(string accountId) =>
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
