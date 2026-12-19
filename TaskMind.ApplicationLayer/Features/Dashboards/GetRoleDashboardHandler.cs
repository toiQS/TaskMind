using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Dashboards;

namespace TaskMind.ApplicationLayer.Features.Dashboards;

public sealed class GetRoleDashboardHandler
    : IRequestHandler<GetRoleDashboardQuery, ServiceResult<DashboardResult>>
{
    private readonly IApplicationDbContext _dbContext;

    public GetRoleDashboardHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceResult<DashboardResult>> Handle(
        GetRoleDashboardQuery query,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query.Role))
            return ServiceResult<DashboardResult>.Failure("Vai trò không hợp lệ.");

        var role = query.Role.Trim();
        var projectCount = await _dbContext.Projects.CountAsync(cancellationToken);
        var chatCount = await _dbContext.Chats.CountAsync(cancellationToken);
        var reviewCount = await _dbContext.Reviews.CountAsync(cancellationToken);

        IReadOnlyList<DashboardMetricResult> metrics = role switch
        {
            "Admin" =>
            [
                new DashboardMetricResult("Người dùng", (await _dbContext.Users.CountAsync(cancellationToken)).ToString(), "Tài khoản cá nhân"),
                new DashboardMetricResult("Công ty", (await _dbContext.Companies.CountAsync(cancellationToken)).ToString(), "Tổ chức doanh nghiệp"),
                new DashboardMetricResult("Trường học", (await _dbContext.Schools.CountAsync(cancellationToken)).ToString(), "Tổ chức giáo dục"),
                new DashboardMetricResult("Dự án", projectCount.ToString(), "Toàn hệ thống")
            ],
            "AdminCompany" or "Staff" or "StaffPM" or "StaffHR" or "Trainer" =>
            [
                new DashboardMetricResult("Dự án", projectCount.ToString(), "Đang được theo dõi"),
                new DashboardMetricResult("Hội thoại", chatCount.ToString(), "Trao đổi doanh nghiệp"),
                new DashboardMetricResult("Đánh giá", reviewCount.ToString(), "Nội dung công khai")
            ],
            "AdminSchool" or "Teacher" or "Student" =>
            [
                new DashboardMetricResult("Khóa học", (await _dbContext.Courses.CountAsync(cancellationToken)).ToString(), "Chương trình đào tạo"),
                new DashboardMetricResult("Dự án", projectCount.ToString(), "Hoạt động học tập"),
                new DashboardMetricResult("Hội thoại", chatCount.ToString(), "Liên lạc nhà trường")
            ],
            "User" =>
            [
                new DashboardMetricResult("Kỹ năng", (await _dbContext.SkillProfiles.CountAsync(cancellationToken)).ToString(), "Hồ sơ kỹ năng"),
                new DashboardMetricResult("Dự án", projectCount.ToString(), "Dự án cá nhân"),
                new DashboardMetricResult("Công việc", (await _dbContext.JobApplications.CountAsync(cancellationToken)).ToString(), "Ứng tuyển"),
                new DashboardMetricResult("Hội thoại", chatCount.ToString(), "Cuộc trò chuyện")
            ],
            _ => Array.Empty<DashboardMetricResult>()
        };

        IReadOnlyList<DashboardShortcutResult> shortcuts = role switch
        {
            "Admin" =>
            [
                new DashboardShortcutResult("Tài khoản", "/admin/accounts"),
                new DashboardShortcutResult("Tổ chức", "/admin/organizations"),
                new DashboardShortcutResult("Dự án", "/admin/projects")
            ],
            "User" =>
            [
                new DashboardShortcutResult("Hồ sơ", "/me/profile"),
                new DashboardShortcutResult("Dự án", "/projects"),
                new DashboardShortcutResult("Việc làm", "/job-postings")
            ],
            _ =>
            [
                new DashboardShortcutResult("Dự án", "/projects"),
                new DashboardShortcutResult("Hội thoại", "/conversations")
            ]
        };

        return ServiceResult<DashboardResult>.Success(
            new DashboardResult(role, metrics, Array.Empty<DashboardActivityResult>(), shortcuts));
    }
}
