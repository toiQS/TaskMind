using System.Collections.ObjectModel;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels;

namespace TaskMind.Apps.ViewModels.Users;

public sealed record UserSectionMenuItem(string Key, string Title, string Symbol);

public sealed class UserDashboardViewModel : RoleDashboardViewModel
{
    private readonly Dictionary<string, ViewModelBase> _sections = new(StringComparer.Ordinal);
    private readonly UserAssessmentsViewModel _assessmentsViewModel = new();
    private UserSectionMenuItem _selectedSection = null!;
    private ViewModelBase _currentSection = null!;

    public UserDashboardViewModel() : base(
        "Người dùng",
        "Quản lý hồ sơ cá nhân, kinh nghiệm, kỹ năng và cơ hội nghề nghiệp.",
        [],
        [],
        [],
        [])
    {
        Sections =
        [
            new("Overview", "Tổng quan", "T"),
            new("Profile", "Thông tin cá nhân", "HS"),
            new("Experience", "Kinh nghiệm", "KN"),
            new("Skills", "Kỹ năng", "K"),
            new("Assessments", "Kiểm tra", "KT"),
            new("Jobs", "Tìm kiếm việc làm", "TD"),
            new("Reviews", "Đánh giá", "DG"),
            new("Conversations", "Hội thoại", "H")
        ];
        _selectedSection = Sections[0];
        _currentSection = CreateSection(_selectedSection.Key);
    }

    public ObservableCollection<UserSectionMenuItem> Sections { get; }
    public UserSectionMenuItem SelectedSection
    {
        get => _selectedSection;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetProperty(ref _selectedSection, value))
                CurrentSection = CreateSection(value.Key);
        }
    }

    public ViewModelBase CurrentSection
    {
        get => _currentSection;
        private set => SetProperty(ref _currentSection, value);
    }

    private ViewModelBase CreateSection(string key)
    {
        if (_sections.TryGetValue(key, out var cached))
            return cached;

        ViewModelBase section = key switch
        {
            "Overview" => new UserOverviewViewModel(),
            "Profile" => new UserProfileViewModel(),
            "Experience" => new UserExperienceViewModel(),
            "Skills" => CreateSkillsViewModel(),
            "Assessments" => _assessmentsViewModel,
            "Jobs" => new UserJobsViewModel(),
            "Reviews" => new UserReviewsViewModel(),
            "Conversations" => new UserConversationsViewModel(),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Danh mục người dùng không được hỗ trợ.")
        };
        _sections.Add(key, section);
        return section;
    }

    private UserSkillsViewModel CreateSkillsViewModel()
    {
        var viewModel = new UserSkillsViewModel();
        viewModel.AssessmentRequested += request =>
        {
            _assessmentsViewModel.BeginAssessment(request);
            SelectedSection = Sections.Single(section => section.Key == "Assessments");
        };
        return viewModel;
    }
}
