using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Admins;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminAccountsViewModel : AdminCategoryViewModel
{
    private ViewModelBase _currentSubview;

    public AdminAccountsViewModel() : base(
        "Quản lý tài khoản",
        "Quản lý tài khoản và rà soát kháng nghị khôi phục quyền truy cập.",
        "Danh sách tài khoản",
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        var workspace = new AdminAccountWorkspace();
        AccountListViewModel = new AdminAccountListViewModel(workspace);
        AccountRequestsViewModel = new AdminAccountRequestsViewModel(workspace);
        AccountRequestsViewModel.Requests.CollectionChanged +=
            (_, _) => OnPropertyChanged(nameof(PendingRequestCount));
        _currentSubview = AccountListViewModel;
        ShowAccountsCommand = new RelayCommand(_ => CurrentSubview = AccountListViewModel);
        ShowRequestsCommand = new RelayCommand(_ => CurrentSubview = AccountRequestsViewModel);
    }

    public AdminAccountListViewModel AccountListViewModel { get; }
    public AdminAccountRequestsViewModel AccountRequestsViewModel { get; }

    public ViewModelBase CurrentSubview
    {
        get => _currentSubview;
        private set
        {
            if (!SetProperty(ref _currentSubview, value))
                return;
            OnPropertyChanged(nameof(IsAccountListSelected));
            OnPropertyChanged(nameof(IsRequestsSelected));
        }
    }

    public bool IsAccountListSelected => ReferenceEquals(CurrentSubview, AccountListViewModel);
    public bool IsRequestsSelected => ReferenceEquals(CurrentSubview, AccountRequestsViewModel);
    public int PendingRequestCount => AccountRequestsViewModel.PendingCount;

    public RelayCommand ShowAccountsCommand { get; }
    public RelayCommand ShowRequestsCommand { get; }
}
