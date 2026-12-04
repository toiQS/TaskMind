using System.Runtime.CompilerServices;
using System.IO;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.ViewModels.Staffs;

namespace TaskMind.Apps.ViewModels.Students;

public static class StudentProjectWorkspaceFactory
{
    private static readonly ConditionalWeakTable<StudentProject, StaffProjectDetailsViewModel> Workspaces = new();

    public static StaffProjectDetailsViewModel GetOrCreate(StudentProject project)
    {
        ArgumentNullException.ThrowIfNull(project);
        return Workspaces.GetValue(project, CreateWorkspace);
    }

    public static void RefreshMembers(StudentProject project)
    {
        ArgumentNullException.ThrowIfNull(project);
        if (Workspaces.TryGetValue(project, out var viewModel))
            viewModel.RefreshMembers(project.Members
                .Select(member => new StaffProjectMember(member.Name, member.Role, member.Initials)));
    }

    private static StaffProjectDetailsViewModel CreateWorkspace(StudentProject project)
    {
        var currentStudentName = StudentProjectsViewModel.PreviewStudentName;
        var staffProject = new StaffProject(
            project.Id,
            project.Title,
            $"{project.CourseName} · {project.Description}",
            project.Role,
            project.Status,
            project.UpdatedAt,
            project.ProgressPercent,
            project.Members
                .Select(member => new StaffProjectMember(member.Name, member.Role, member.Initials))
                .ToArray(),
            project.Milestones.Select(milestone => new StaffProjectMilestone(
                milestone.Title,
                milestone.DueAt,
                milestone.Tasks.Select(task => new StaffProjectMilestoneRequirement(
                    Guid.NewGuid().ToString("N"),
                    task.Title,
                    task.Weight,
                    task.IsCompleted,
                    string.IsNullOrWhiteSpace(task.AssigneeName) ? currentStudentName : task.AssigneeName))
                    .ToArray()))
                .ToArray(),
            CreateEnvironments(project));
        var currentUser = new StaffUserContext(
            currentStudentName,
            StudentProjectsViewModel.PreviewStudentEmail,
            "Trưởng nhóm dự án học tập",
            StaffPositionLevel.Manager,
            "Nhà trường");
        var viewModel = new StaffProjectDetailsViewModel(staffProject, currentUser);
        viewModel.ProjectUpdated += updatedProject =>
        {
            var members = updatedProject.Members
                .Select(member => new StudentProjectMember(
                    member.Name,
                    member.Role,
                    GetInitials(member.Name)))
                .ToArray();
            project.UpdateMembers(members);
            viewModel.RefreshMembers(updatedProject.Members);
            project.UpdateMilestones(updatedProject.Milestones.Select(milestone =>
            {
                var existingMilestone = project.Milestones.FirstOrDefault(item => item.Title == milestone.Title);
                return new StudentProjectMilestone(
                    milestone.Title,
                    existingMilestone?.DueAt ?? $"Cập nhật {DateTime.Now:HH:mm}",
                    milestone.Requirements.Select(requirement => new StudentProjectTask(
                        requirement.Title,
                        requirement.IsCompleted,
                        requirement.AssigneeName,
                        requirement.Weight)));
            }), updatedProject.UpdatedAt);
        };
        return viewModel;
    }

    private static IReadOnlyList<StaffProjectEnvironment> CreateEnvironments(StudentProject project)
    {
        var projectRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "TaskMind",
            "StudentProjects",
            project.Id);

        return
        [
            new StaffProjectEnvironment(
                "Development",
                "Môi trường dev",
                Path.Combine(projectRoot, "dev"),
                [
                    new StaffProjectChange(
                        "src/Student/ProjectDashboard.xaml",
                        "Modified",
                        2,
                        1,
                        [
                            new("context", "18", "18", "<Grid>"),
                            new("deletion", "19", "", "    <TextBlock Text=\"Tiến độ\" />"),
                            new("addition", "", "19", "    <TextBlock Text=\"Tiến độ dự án\" />"),
                            new("addition", "", "20", "</Grid>")
                        ])
                ],
                [
                    new("Nguyễn Minh Anh", "Cập nhật giao diện tiến độ môi trường dev", "09:15 hôm nay", 1)
                ],
                [
                    "[09:15:02] [INFO] Development workspace initialized",
                    "[09:16:10] [BUILD] Student project preview ready"
                ]),
            new StaffProjectEnvironment(
                "Production",
                "Môi trường sản phẩm",
                Path.Combine(projectRoot, "product"),
                [
                    new StaffProjectChange(
                        "release/StudentProjectSummary.md",
                        "Added",
                        2,
                        0,
                        [
                            new("addition", "", "1", "# Bản phát hành học tập"),
                            new("addition", "", "2", "Trạng thái nghiệm thu: đang chuẩn bị")
                        ])
                ],
                [
                    new("Nhà trường", "Tạo bản ghi phát hành sản phẩm ban đầu", "Hôm qua", 1)
                ],
                [
                    "[08:30:00] [INFO] Product workspace initialized",
                    "[08:30:01] [RELEASE] Chưa triển khai lên môi trường thật"
                ])
        ];
    }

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
