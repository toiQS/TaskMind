using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyRecruitmentViewModel : CompanyManagementViewModel
{
    private static readonly CompanyManagementAction Publish =
        new("Publish", "Đăng tin", "Đăng tin tuyển dụng này?", false);
    private static readonly CompanyManagementAction Close =
        new("Close", "Đóng tin", "Đóng tin tuyển dụng này?", false);
    private static readonly CompanyManagementAction Cancel =
        new("Cancel", "Hủy tin", "Hủy tin tuyển dụng này?", true);

    public CompanyRecruitmentViewModel() : base(
        "Tuyển dụng",
        "Quản lý tin tuyển dụng, xem thông tin vị trí và điều chỉnh trạng thái đăng tin.",
        [
            CreatePosting(Guid.NewGuid(), "Product Designer", "Toàn thời gian · TP. Hồ Chí Minh",
                "Đang mở", "Tìm kiếm Product Designer tham gia nhóm sản phẩm số.",
                "12 hồ sơ · Đăng 20/11/2026", [new("Cấp độ", "Middle"), new("Địa điểm", "TP. Hồ Chí Minh"), new("Hồ sơ ứng tuyển", "12")],
                [Close, Cancel], new(20_000_000m, null)),
            CreatePosting(Guid.NewGuid(), "Backend Developer", "Toàn thời gian · Làm việc kết hợp",
                "Đang mở", "Phát triển dịch vụ nền tảng và API cho các sản phẩm doanh nghiệp.",
                "8 hồ sơ · Đăng 25/11/2026", [new("Cấp độ", "Junior/Middle"), new("Địa điểm", "Làm việc kết hợp"), new("Hồ sơ ứng tuyển", "8")],
                [Close, Cancel], new(18_000_000m, 28_000_000m)),
            CreatePosting(Guid.NewGuid(), "Chuyên viên kiểm thử", "Toàn thời gian · Hà Nội",
                "Bản nháp", "Tham gia xây dựng kế hoạch kiểm thử chất lượng sản phẩm.",
                "Cập nhật 30/11/2026", [new("Cấp độ", "Junior"), new("Địa điểm", "Hà Nội"), new("Hồ sơ ứng tuyển", "0")],
                [Publish, Cancel], new(12_000_000m, 16_000_000m)),
            CreatePosting(Guid.NewGuid(), "Thực tập sinh Marketing", "Thực tập · TP. Hồ Chí Minh",
                "Đã đóng", "Hỗ trợ triển khai nội dung truyền thông và chiến dịch marketing.",
                "Đã nhận 24 hồ sơ", [new("Cấp độ", "Thực tập"), new("Mức lương", "Thỏa thuận"), new("Địa điểm", "TP. Hồ Chí Minh"), new("Hồ sơ ứng tuyển", "24")],
                [])
        ],
        canCreateNew: true)
    {
    }
    public override bool IsRecruitmentManagement => true;

    protected override CompanyManagementRecord ApplyAction(
        CompanyManagementRecord record,
        CompanyManagementAction action,
        string reason)
    {
        return action.Key switch
        {
            "Publish" when record.Status == "Bản nháp" =>
                record with { Status = "Đang mở", Actions = [Close, Cancel] },
            "Close" when record.Status == "Đang mở" =>
                record with { Status = "Đã đóng", Actions = [] },
            "Cancel" when record.Status is "Bản nháp" or "Đang mở" =>
                record with { Status = "Đã hủy", Actions = [] },
            _ => throw new InvalidOperationException("Không thể thực hiện thao tác với tin tuyển dụng này.")
        };
    }

    protected override CompanyManagementRecord CreateRecord()
    {
        var title = NewRecordTitle.Trim();
        var position = NewPosition.Trim();
        var employmentType = NewEmploymentType;
        var workingTime = NewWorkingTime.Trim();
        var location = NewRecordLocation.Trim();
        var jobDescription = NewRecordDescription.Trim();
        var jobRequirements = NewJobRequirements.Trim();
        var benefits = NewBenefits.Trim();
        var salary = BuildSalary();
        var subtitle = IsRecruitmentLocationVisible
            ? $"{position} · {employmentType} · {location}"
            : $"{position} · {employmentType}";
        var details = new List<CompanyManagementDetail>
        {
            new("Vị trí / bộ phận", position),
            new("Chức danh", title),
            new("Hình thức làm việc", employmentType),
            new("Thời gian làm việc", workingTime)
        };
        if (IsRecruitmentLocationVisible)
            details.Add(new("Địa điểm làm việc", location));
        details.Add(new("Phúc lợi / chế độ", benefits));
        details.Add(new("Hồ sơ ứng tuyển", "0"));

        return CreatePosting(
            Guid.NewGuid(),
            title,
            subtitle,
            "Bản nháp",
            BuildJobContent(jobDescription, jobRequirements),
            "Vừa tạo trong bản xem trước",
            details,
            [Publish, Cancel],
            salary,
            new CompanyRecruitmentDetails(
                position,
                title,
                employmentType,
                workingTime,
                salary,
                benefits,
                jobDescription,
                jobRequirements));
    }

    protected override string? ValidateNewRecord()
    {
        if (string.IsNullOrWhiteSpace(NewPosition))
            return "Vui lòng nhập vị trí hoặc bộ phận tuyển dụng.";

        if (string.IsNullOrWhiteSpace(NewWorkingTime))
            return "Vui lòng nhập thời gian làm việc.";

        if (IsRecruitmentLocationVisible && string.IsNullOrWhiteSpace(NewRecordLocation))
            return "Vui lòng nhập địa điểm làm việc.";

        if (string.IsNullOrWhiteSpace(NewBenefits))
            return "Vui lòng nhập thông tin lương thưởng hoặc chế độ.";

        if (string.IsNullOrWhiteSpace(NewRecordDescription))
            return "Vui lòng nhập mô tả công việc.";

        if (string.IsNullOrWhiteSpace(NewJobRequirements))
            return "Vui lòng nhập yêu cầu công việc.";

        if (IsFixedSalary)
            return TryParseSalary(NewSalaryAmount, out _)
                ? null
                : "Vui lòng nhập mức lương cố định hợp lệ bằng số VNĐ.";

        if (!IsSalaryRange ||
            !TryParseSalary(NewSalaryMinimum, out var minimum) ||
            !TryParseSalary(NewSalaryMaximum, out var maximum) ||
            maximum <= minimum)
            return "Vui lòng nhập khoảng lương hợp lệ; mức tối đa phải lớn hơn mức tối thiểu.";

        return null;
    }

    private CompanyRecruitmentSalary BuildSalary()
    {
        if (IsFixedSalary)
        {
            TryParseSalary(NewSalaryAmount, out var amount);
            return new(amount, null);
        }

        TryParseSalary(NewSalaryMinimum, out var minimum);
        TryParseSalary(NewSalaryMaximum, out var maximum);
        return new(minimum, maximum);
    }

    private static bool TryParseSalary(string value, out decimal amount)
    {
        return (decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out amount) ||
                decimal.TryParse(value, NumberStyles.Number, CultureInfo.GetCultureInfo("vi-VN"), out amount)) &&
               amount > 0 &&
               amount == decimal.Truncate(amount);
    }

    private static string BuildJobContent(string jobDescription, string jobRequirements) =>
        new StringBuilder()
            .AppendLine("MÔ TẢ CÔNG VIỆC")
            .AppendLine(jobDescription)
            .AppendLine()
            .AppendLine("YÊU CẦU CÔNG VIỆC")
            .Append(jobRequirements)
            .ToString();

    private static CompanyManagementRecord CreatePosting(
        Guid id,
        string title,
        string subtitle,
        string status,
        string description,
        string metadata,
        IReadOnlyList<CompanyManagementDetail> details,
        IReadOnlyList<CompanyManagementAction> actions,
        CompanyRecruitmentSalary? salary = null,
        CompanyRecruitmentDetails? recruitmentDetails = null)
    {
        var recordDetails = new List<CompanyManagementDetail>(details);
        if (salary is not null)
            recordDetails.Add(new("Mức lương", salary.Label));
        recordDetails.Add(new("Cập nhật", metadata));
        return new(id, title, subtitle, status, description, "T", recordDetails, actions, salary,
            RecruitmentDetails: recruitmentDetails);
    }
}
