using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Students;

namespace TaskMind.Apps.ViewModels.Students;

public static class StudentProjectConversationStore
{
    private static readonly Dictionary<Guid, StudentProject> ObservedProjects = [];

    public static ObservableCollection<StudentConversation> Conversations { get; } =
    [
        new("Giảng viên lớp .NET", "Lớp Lập trình .NET · Học kỳ I",
            ["Cô Minh · Giảng viên", "Nguyễn Minh Anh · Học viên", "Trần Quốc Bảo · Học viên"],
            [
                new("Cô Minh", "Tài liệu buổi học tiếp theo đã sẵn sàng.", DateTime.Today.AddHours(9)),
                new("Bạn", "Em cảm ơn cô, em sẽ xem trước tài liệu ạ.", DateTime.Today.AddHours(9).AddMinutes(12))
            ]),
        new("Nhóm dự án GreenTech", "Dự án học tập · GreenTech",
            ["Nguyễn Minh Anh · Học viên", "Phạm Quốc Bảo · Học viên", "Võ Ngọc Mai · Học viên"],
            [
                new("Phạm Quốc Bảo", "Bản kiểm thử đã sẵn sàng.", DateTime.Today.AddHours(10)),
                new("Bạn", "Mình sẽ xem lại trong hôm nay.", DateTime.Today.AddHours(10).AddMinutes(15))
            ]),
        new("Phòng Đào tạo", "Thông báo nhà trường",
            ["Phòng Đào tạo · Nhà trường", "Nguyễn Minh Anh · Học viên"],
            [new("Phòng Đào tạo", "Kế hoạch học kỳ mới đã được cập nhật.", DateTime.Today.AddDays(-1).AddHours(15))])
    ];

    public static void SyncProjectConversation(StudentProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        if (!ObservedProjects.ContainsKey(project.Id))
        {
            ObservedProjects.Add(project.Id, project);
            project.PropertyChanged += OnProjectPropertyChanged;
        }

        var conversation = Conversations.FirstOrDefault(item => item.ProjectId == project.Id);
        if (conversation is null)
        {
            var shortProjectName = project.Title.Split(" - ", 2, StringSplitOptions.None)[0];
            conversation = Conversations.FirstOrDefault(item =>
                item.ProjectId is null &&
                string.Equals(item.Title, $"Nhóm dự án {shortProjectName}", StringComparison.OrdinalIgnoreCase) &&
                item.Context.StartsWith("Dự án học tập ·", StringComparison.Ordinal));
        }

        conversation ??= new StudentConversation(
            $"Nhóm dự án {project.Title}",
            $"Dự án học tập · {project.Title}",
            project.Members.Select(FormatMember),
            [],
            project.Id);
        conversation.SyncProject(
            project.Id,
            project.Title,
            project.Members.Select(FormatMember));
        if (!Conversations.Contains(conversation))
            Conversations.Add(conversation);
    }

    private static string FormatMember(StudentProjectMember member) =>
        $"{member.Name} · Học viên";

    private static void OnProjectPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (sender is StudentProject project && args.PropertyName == nameof(StudentProject.Members))
            SyncProjectConversation(project);
    }
}
