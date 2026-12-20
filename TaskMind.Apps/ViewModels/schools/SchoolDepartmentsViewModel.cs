using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows.Input;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolDepartmentsViewModel : SchoolEditableManagementViewModel
{
    public SchoolDepartmentsViewModel() : base(
        "Quản lý phòng ban",
        "Tổ chức các đơn vị và đầu mối phụ trách trong nhà trường.",
        [
            new(Guid.NewGuid(), "Phòng Đào tạo", "Quản lý kế hoạch và chương trình đào tạo.", teachers:
                ["Nguyễn Thu Hà · Toán học", "Trần Minh Quân · Vật lý"]),
            new(Guid.NewGuid(), "Phòng Công nghệ", "Hỗ trợ nền tảng và thiết bị học tập.", teachers:
                ["Lê Quốc Long · Công nghệ thông tin", "Phạm Ngọc Mai · Khoa học dữ liệu"]),
            new(Guid.NewGuid(), "Phòng Công tác học viên", "Hỗ trợ và theo dõi học viên.", teachers:
                ["Võ Thanh Tâm · Công tác học viên"])
        ])
    {
        InitializeEditState();
        _ = LoadAsync();
    }

    public sealed record DepartmentPage(IReadOnlyList<DepartmentResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record DepartmentResponse(Guid Id, Guid SchoolId, string Name, string Description, string Status);

    private async Task LoadAsync()
    {
        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            DataNotice = "Không thể tải phòng ban: thiếu organizationId của trường.";
            return;
        }
        var response = await ApiServices.Shared.GetAsync<DepartmentPage>(
            $"schools/{schoolId}/departments");
        if (!response.Succeeded || response.Data is null)
        {
            DataNotice = "KHÔNG THỂ TẢI API: " + response.Message;
            return;
        }
        Records.Clear();
        foreach (var item in response.Data.Items)
            Records.Add(new SchoolManagementRecord(
                item.Id,
                item.Name,
                item.Description,
                isActive: !string.Equals(item.Status, "Inactive", StringComparison.OrdinalIgnoreCase)));
        SelectedRecord = Records.FirstOrDefault();
        DataNotice = "DANH SÁCH PHÒNG BAN TỪ API";
    }

    protected override async Task<bool> CreateRecordViaApiAsync(string name, string detail)
    {
        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            StatusMessage = "Không thể tạo phòng ban: thiếu organizationId của trường.";
            return true;
        }
        var response = await ApiServices.Shared.PostAsync<DepartmentResponse>(
            $"schools/{schoolId}/departments",
            new { name, description = detail });
        if (!response.Succeeded || response.Data is null)
        {
            StatusMessage = "Không thể tạo phòng ban: " + response.Message;
            return true;
        }
        var record = new SchoolManagementRecord(
            response.Data.Id,
            response.Data.Name,
            response.Data.Description,
            isActive: !string.Equals(response.Data.Status, "Inactive", StringComparison.OrdinalIgnoreCase));
        Records.Insert(0, record);
        SelectedRecord = record;
        StatusMessage = $"Đã tạo phòng ban “{name}” qua API.";
        return true;
    }
}

