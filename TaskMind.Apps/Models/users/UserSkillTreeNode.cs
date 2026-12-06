using System.Collections.ObjectModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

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

