using Microsoft.AspNetCore.Mvc;
using MediatR;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Provides role-specific overview metrics, recent activity and shortcuts.
/// <para>VI: Cung cấp chỉ số tổng quan, hoạt động gần đây và lối tắt theo từng vai trò.</para>
/// </summary>
public sealed class DashboardsController : ApiScaffoldControllerBase
{
    public DashboardsController(IMediator mediator) : base(mediator) { }

    /// <summary>
    ///     Loads the overview cards for the selected Admin, Company, School, Staff, Teacher,
    ///     Student or User workspace.
    /// <para>VI: Tải các thẻ tổng quan cho không gian Quản trị, Công ty, Trường học, Nhân
    ///     viên, Giáo viên, Học viên hoặc Người dùng.</para>
    /// </summary>
    [HttpGet("dashboards/{role}")]
    [EndpointSummary("Get role dashboard / Lấy bảng điều khiển theo vai trò")]
    public ActionResult<ApiResult<DashboardResult>> GetDashboard(string role) =>
        NotImplemented<DashboardResult>(nameof(GetDashboard));
}
