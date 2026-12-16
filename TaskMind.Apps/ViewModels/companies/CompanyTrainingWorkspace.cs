using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Companies;

namespace TaskMind.Apps.ViewModels.Companies;

internal static class CompanyTrainingWorkspace
{
    internal static ObservableCollection<CompanyTrainingProgram> Programs { get; } =
    [
        new(
            Guid.Parse("cd4802f7-f610-4db4-b4b2-a0e1aa8cf201"),
            "Onboarding kỹ sư phần mềm",
            "Quy trình phát triển sản phẩm",
            "Làm quen quy trình Git, review code và phát hành bản thử nghiệm.",
            "Nguyễn Hoàng Yến",
            "15/12/2026",
            null,
            ["Nền tảng học tập số", "GreenTech"],
            "Chờ duyệt"),
        new(
            Guid.Parse("cd4802f7-f610-4db4-b4b2-a0e1aa8cf202"),
            "Hội nhập đội ngũ sản phẩm",
            "Sản phẩm và phối hợp liên phòng ban",
            "Hoàn thành tài liệu sản phẩm, tham gia buổi bàn giao và nộp bản tổng kết.",
            "Lê Minh Khang",
            "12/12/2026",
            "Trần Minh Anh",
            ["Nền tảng học tập số"],
            "Đã duyệt · Đã giao",
            1,
            steps:
            [
                new("Nền tảng học tập số", "Đọc tài liệu sản phẩm và hoàn tất phần giới thiệu.", true),
                new("Nền tảng học tập số", "Tham gia bàn giao và gửi bản tổng kết.")
            ]),
        new(
            Guid.Parse("cd4802f7-f610-4db4-b4b2-a0e1aa8cf204"),
            "Thực hành triển khai tính năng",
            "Quy trình phát triển sản phẩm",
            "Tạo nhánh tính năng, bổ sung kiểm thử và gửi pull request theo checklist.",
            "Nguyễn Hoàng Yến",
            "14/12/2026",
            null,
            ["Nền tảng học tập số", "GreenTech"],
            "Đã duyệt · Chưa giao",
            2,
            steps:
            [
                new("Nền tảng học tập số", "Tạo nhánh tính năng và hoàn thiện thay đổi."),
                new("GreenTech", "Bổ sung kiểm thử và gửi pull request.")
            ]),
        new(
            Guid.Parse("cd4802f7-f610-4db4-b4b2-a0e1aa8cf205"),
            "Lộ trình hội nhập nhân sự mới",
            "Làm quen dự án và quy trình làm việc",
            "Hoàn thành các đầu việc nền tảng trong từng dự án và cập nhật tiến độ với người hướng dẫn.",
            "Lê Minh Khang",
            "15/12/2026",
            "Nguyễn Hoàng Yến",
            ["Nền tảng học tập số", "GreenTech"],
            "Đã duyệt · Đã giao",
            3,
            steps:
            [
                new("Nền tảng học tập số", "Đọc tài liệu dự án và dựng môi trường làm việc.", true),
                new("GreenTech", "Hoàn thành một đầu việc nhỏ có người hướng dẫn review.")
            ]),
        new(
            Guid.Parse("cd4802f7-f610-4db4-b4b2-a0e1aa8cf203"),
            "Làm quen quy trình hỗ trợ khách hàng",
            "Quy trình chăm sóc khách hàng",
            "Thực hành xử lý tình huống và cập nhật hướng dẫn nội bộ.",
            "Nguyễn Hoàng Yến",
            "10/12/2026",
            "Nguyễn Gia Bảo",
            ["GreenTech"],
            "Không duyệt",
            reviewNote: "Vui lòng bổ sung đầu ra cần đạt và thời hạn hoàn thành.")
    ];
}
