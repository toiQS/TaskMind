using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Users;

public static class UserConversationStore
{
    private const string CurrentUserName = "Nguyễn Minh Anh";

    public static ObservableCollection<UserConversation> Conversations { get; } =
    [
        new("GreenTech - Tuyển dụng", "Liên hệ với doanh nghiệp",
            [new(CurrentUserName, "Người dùng"), new("Lê Thanh Hà", "Nhà tuyển dụng")],
            [new("Lê Thanh Hà", "Hồ sơ của bạn đã được tiếp nhận.", DateTime.Today.AddHours(9))]),
        new("Nhóm dự án TaskMind", "Trao đổi cộng đồng",
            [new(CurrentUserName, "Người dùng"), new("Trần Quốc Bảo", "Người dùng")],
            [new("Trần Quốc Bảo", "Bản demo đã sẵn sàng để xem.", DateTime.Today.AddHours(10))])
    ];

    public static void SyncProjectConversation(UserPersonalProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        var conversation = Conversations.FirstOrDefault(item => item.ProjectId == project.Id);
        conversation ??= new UserConversation(
            $"Dự án cá nhân · {project.Title}",
            "Dự án cá nhân",
            [new(CurrentUserName, "Chủ dự án")],
            [],
            project.Id);
        conversation.SyncProject(
            project.Id,
            project.Title,
            [new UserConversationMember(CurrentUserName, "Chủ dự án")]);
        if (!Conversations.Contains(conversation))
            Conversations.Add(conversation);
    }
}
