using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminModerationViewModel : ViewModelBase
{
    private ViewModelBase _currentSubview;

    public AdminModerationViewModel()
    {
        ReviewsViewModel = new AdminReviewModerationViewModel();
        RecruitmentViewModel = new AdminRecruitmentModerationViewModel();
        _currentSubview = ReviewsViewModel;

        ShowReviewsCommand = new RelayCommand(_ => CurrentSubview = ReviewsViewModel);
        ShowRecruitmentCommand = new RelayCommand(_ => CurrentSubview = RecruitmentViewModel);
        ReviewsViewModel.Items.CollectionChanged += (_, _) =>
            OnPropertyChanged(nameof(PendingCount));
        RecruitmentViewModel.Items.CollectionChanged += (_, _) =>
            OnPropertyChanged(nameof(PendingCount));
    }

    public AdminReviewModerationViewModel ReviewsViewModel { get; }
    public AdminRecruitmentModerationViewModel RecruitmentViewModel { get; }

    public ViewModelBase CurrentSubview
    {
        get => _currentSubview;
        private set
        {
            if (!SetProperty(ref _currentSubview, value))
                return;
            OnPropertyChanged(nameof(IsReviewsSelected));
            OnPropertyChanged(nameof(IsRecruitmentSelected));
        }
    }

    public bool IsReviewsSelected => ReferenceEquals(CurrentSubview, ReviewsViewModel);
    public bool IsRecruitmentSelected => ReferenceEquals(CurrentSubview, RecruitmentViewModel);
    public int PendingCount =>
        ReviewsViewModel.ActionableCount +
        RecruitmentViewModel.ActionableCount;

    public RelayCommand ShowReviewsCommand { get; }
    public RelayCommand ShowRecruitmentCommand { get; }
}
