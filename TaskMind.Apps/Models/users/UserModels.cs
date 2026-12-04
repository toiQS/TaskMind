using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Users;

public sealed record UserExperience(
    string Title,
    string Organization,
    string Role,
    string StartDate,
    string EndDate,
    string Description,
    bool IsEducation);

public sealed record UserSkill(
    string Name,
    string Category,
    int Level,
    string ParentName = "")
{
    public string LevelLabel => Level switch
    {
        1 => "Mới bắt đầu",
        2 => "Cơ bản",
        3 => "Trung cấp",
        4 => "Nâng cao",
        5 => "Chuyên gia",
        _ => "Chưa xác định"
    };
}

public sealed record UserJob(
    string Title,
    string Company,
    string Location,
    string JobType,
    string Industry,
    string ExperienceLevel,
    string Description,
    string Requirements,
    string Contact,
    string Deadline,
    bool IsEligible = true);

public sealed record UserColleague(
    string Name,
    string Role,
    string Company,
    string Position);

public sealed class UserSkillTreeNode
{
    public UserSkillTreeNode(string name, string levelLabel = "")
    {
        Name = name;
        LevelLabel = levelLabel;
    }

    public string Name { get; }
    public string LevelLabel { get; }
    public ObservableCollection<UserSkillTreeNode> Children { get; } = [];
}

public sealed record UserReview(
    string PersonName,
    string Role,
    string Company,
    string Position,
    string Comment,
    int Score,
    bool IsSent);

public sealed record UserConversationMember(string Name, string Role);

public sealed class UserConversationMessage
{
    public UserConversationMessage(string sender, string content, DateTime sentAt)
    {
        Sender = sender;
        Content = content;
        SentAt = sentAt;
    }

    public string Sender { get; }
    public string Content { get; }
    public DateTime SentAt { get; }
    public string TimeLabel => SentAt.ToString("HH:mm");
}

public sealed class UserConversation
{
    public UserConversation(
        string title,
        string context,
        IEnumerable<UserConversationMember> members,
        IEnumerable<UserConversationMessage> messages)
    {
        Title = title;
        Context = context;
        Members = new(members);
        Messages = new(messages);
    }

    public string Title { get; }
    public string Context { get; }
    public ObservableCollection<UserConversationMember> Members { get; }
    public ObservableCollection<UserConversationMessage> Messages { get; }
}
