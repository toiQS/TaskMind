using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Net.Mail;
using System.Windows.Input;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Models.Students;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Schools;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentIndependentProject : ViewModelBase
{
    public StudentIndependentProject(
        StudentProject project,
        DateTime createdAt,
        StudentIndependentProjectMember owner)
    {
        Project = project;
        CreatedAt = createdAt;
        Members = [owner];
        Invitations = [];
        Members.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(MemberCount));
            Project.UpdateMembers(Members.Select(member =>
                new StudentProjectMember(member.Name, member.Role, GetInitials(member.Name))));
        };
        Invitations.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasInvitations));
            OnPropertyChanged(nameof(HasNoInvitations));
        };
    }

    public StudentProject Project { get; }
    public Guid Id => Project.Id;
    public string Title => Project.Title;
    public string Description => Project.Description;
    public DateTime CreatedAt { get; }
    public ObservableCollection<StudentIndependentProjectMember> Members { get; }
    public ObservableCollection<StudentProjectInvitationViewModel> Invitations { get; }
    public int MemberCount => Members.Count;
    public bool HasInvitations => Invitations.Count > 0;
    public bool HasNoInvitations => !HasInvitations;

    private static string GetInitials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "HV",
            1 => parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant(),
            _ => $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant()
        };
    }
}

