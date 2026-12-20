using System.Collections.ObjectModel;
using System.Globalization;
using TaskMind.Apps.Models.Admins;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminServicePackagesViewModel : ViewModelBase
{
    private readonly AdminServicePackageWorkspace _workspace;
    private AdminServicePackage? _editingPackage;
    private AdminOrganizationPackageAssignment? _selectedAssignment;
    private string _searchText = string.Empty;
    private string _selectedStatusFilter = "Mọi trạng thái";
    private string _newPackageName = string.Empty;
    private string _selectedPackageAudience = "Both";
    private string _newPackagePrice = string.Empty;
    private string _selectedBillingCycle = "Monthly";
    private string _packageBenefitsText = string.Empty;
    private bool _isPackageActive = true;
    private string _packageReason = string.Empty;
    private string _packageFormMessage = string.Empty;
    private Guid _selectedAssignmentPackageId;
    private string _assignmentReason = string.Empty;
    private string _assignmentMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isPackageDialogOpen;
    private bool _isAssignmentDialogOpen;
    private bool _isAssignmentsTabSelected;
    private string _dataNotice = "Đang tải gói dịch vụ từ máy chủ…";

    public AdminServicePackagesViewModel(AdminServicePackageWorkspace workspace)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));

        _workspace.Packages.CollectionChanged += (_, _) => RefreshPackages();
        _workspace.Assignments.CollectionChanged += (_, _) => RefreshAssignments();
        _workspace.AuditEntries.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(RecentAuditEntries));
            OnPropertyChanged(nameof(HasAuditEntries));
        };

        SelectCatalogCommand = new RelayCommand(_ => IsAssignmentsTabSelected = false);
        SelectAssignmentsCommand = new RelayCommand(_ => IsAssignmentsTabSelected = true);
        OpenCreatePackageCommand = new RelayCommand(_ => OpenCreatePackageDialog());
        OpenEditPackageCommand = new RelayCommand(EditPackage);
        ClosePackageDialogCommand = new RelayCommand(_ => ClosePackageDialog());
        SavePackageCommand = new RelayCommand(_ => SavePackage());
        OpenAssignmentCommand = new RelayCommand(OpenAssignment);
        CloseAssignmentDialogCommand = new RelayCommand(_ => CloseAssignmentDialog());
        SaveAssignmentCommand = new RelayCommand(_ => SaveAssignment());
        _workspace.Packages.Clear();
        _workspace.Assignments.Clear();
        _ = LoadPackagesAsync();
    }

    public ObservableCollection<AdminServicePackage> Packages => _workspace.Packages;
    public ObservableCollection<AdminOrganizationPackageAssignment> Assignments => _workspace.Assignments;

    public ObservableCollection<string> PackageStatusFilters { get; } =
    [
        "Mọi trạng thái",
        "Đang hoạt động",
        "Ngừng kinh doanh"
    ];

    public ObservableCollection<AdminPackageOption> PackageAudienceOptions { get; } =
    [
        new("Both", "Công ty và trường"),
        new("Company", "Cơ sở việc làm"),
        new("School", "Cơ sở giảng dạy")
    ];

    public ObservableCollection<AdminPackageOption> BillingCycleOptions { get; } =
    [
        new("Monthly", "Hàng tháng"),
        new("Quarterly", "Hàng quý"),
        new("Yearly", "Hàng năm")
    ];

    public IEnumerable<AdminServicePackage> FilteredPackages
    {
        get
        {
            var search = SearchText.Trim();
            return Packages
                .Where(package => SelectedStatusFilter == "Mọi trạng thái" ||
                                  package.StatusLabel == SelectedStatusFilter)
                .Where(package => search.Length == 0 ||
                                  package.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                  package.AppliesToLabel.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                  package.Benefits.Any(benefit =>
                                      benefit.Contains(search, StringComparison.OrdinalIgnoreCase)))
                .ToArray();
        }
    }

    public IEnumerable<AdminServicePackage> AvailablePackages =>
        _selectedAssignment is null
            ? Array.Empty<AdminServicePackage>()
            : Packages.Where(package => package.IsActive &&
                                        AppliesToOrganization(package.AppliesTo, _selectedAssignment.OrganizationType))
                .ToArray();

    public IEnumerable<AdminServicePackageAuditEntry> RecentAuditEntries =>
        _workspace.AuditEntries.OrderByDescending(entry => entry.OccurredAtUtc).Take(8).ToArray();
    public int PackageCount => Packages.Count;
    public int ActivePackageCount => Packages.Count(package => package.IsActive);
    public int AssignedOrganizationCount => Assignments.Count;
    public bool HasNoPackages => !FilteredPackages.Any();
    public bool HasAuditEntries => _workspace.AuditEntries.Count > 0;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool IsCatalogSelected => !IsAssignmentsTabSelected;
    public bool IsPackageEditing => _editingPackage is not null;
    public string PackageDialogTitle => IsPackageEditing ? "Chỉnh sửa gói dịch vụ" : "Tạo gói dịch vụ";
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                OnPropertyChanged(nameof(FilteredPackages));
                OnPropertyChanged(nameof(HasNoPackages));
            }
        }
    }

    public string SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetProperty(ref _selectedStatusFilter, value))
            {
                OnPropertyChanged(nameof(FilteredPackages));
                OnPropertyChanged(nameof(HasNoPackages));
            }
        }
    }

    public bool IsAssignmentsTabSelected
    {
        get => _isAssignmentsTabSelected;
        private set
        {
            if (SetProperty(ref _isAssignmentsTabSelected, value))
            {
                OnPropertyChanged(nameof(IsCatalogSelected));
                OnPropertyChanged(nameof(IsAssignmentsSelected));
            }
        }
    }

    public bool IsAssignmentsSelected => IsAssignmentsTabSelected;

    public string NewPackageName
    {
        get => _newPackageName;
        set => SetProperty(ref _newPackageName, value);
    }

    public string SelectedPackageAudience
    {
        get => _selectedPackageAudience;
        set => SetProperty(ref _selectedPackageAudience, value);
    }

    public string NewPackagePrice
    {
        get => _newPackagePrice;
        set => SetProperty(ref _newPackagePrice, value);
    }

    public string SelectedBillingCycle
    {
        get => _selectedBillingCycle;
        set => SetProperty(ref _selectedBillingCycle, value);
    }

    public string PackageBenefitsText
    {
        get => _packageBenefitsText;
        set => SetProperty(ref _packageBenefitsText, value);
    }

    public bool IsPackageActive
    {
        get => _isPackageActive;
        set => SetProperty(ref _isPackageActive, value);
    }

    public string PackageReason
    {
        get => _packageReason;
        set => SetProperty(ref _packageReason, value);
    }

    public string PackageFormMessage
    {
        get => _packageFormMessage;
        private set => SetProperty(ref _packageFormMessage, value);
    }

    public bool IsPackageDialogOpen
    {
        get => _isPackageDialogOpen;
        private set => SetProperty(ref _isPackageDialogOpen, value);
    }

    public Guid SelectedAssignmentPackageId
    {
        get => _selectedAssignmentPackageId;
        set => SetProperty(ref _selectedAssignmentPackageId, value);
    }

    public string AssignmentReason
    {
        get => _assignmentReason;
        set => SetProperty(ref _assignmentReason, value);
    }

    public string AssignmentMessage
    {
        get => _assignmentMessage;
        private set => SetProperty(ref _assignmentMessage, value);
    }

    public bool IsAssignmentDialogOpen
    {
        get => _isAssignmentDialogOpen;
        private set => SetProperty(ref _isAssignmentDialogOpen, value);
    }

    public AdminOrganizationPackageAssignment? SelectedAssignment
    {
        get => _selectedAssignment;
        private set
        {
            if (SetProperty(ref _selectedAssignment, value))
                OnPropertyChanged(nameof(AvailablePackages));
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    public RelayCommand SelectCatalogCommand { get; }
    public RelayCommand SelectAssignmentsCommand { get; }
    public RelayCommand OpenCreatePackageCommand { get; }
    public RelayCommand OpenEditPackageCommand { get; }
    public RelayCommand ClosePackageDialogCommand { get; }
    public RelayCommand SavePackageCommand { get; }
    public RelayCommand OpenAssignmentCommand { get; }
    public RelayCommand CloseAssignmentDialogCommand { get; }
    public RelayCommand SaveAssignmentCommand { get; }

    private void RefreshPackages()
    {
        OnPropertyChanged(nameof(FilteredPackages));
        OnPropertyChanged(nameof(AvailablePackages));
        OnPropertyChanged(nameof(PackageCount));
        OnPropertyChanged(nameof(ActivePackageCount));
        OnPropertyChanged(nameof(HasNoPackages));
    }

    private void RefreshAssignments()
    {
        OnPropertyChanged(nameof(Assignments));
        OnPropertyChanged(nameof(AssignedOrganizationCount));
        OnPropertyChanged(nameof(AvailablePackages));
    }

    private void OpenCreatePackageDialog()
    {
        _editingPackage = null;
        NewPackageName = string.Empty;
        SelectedPackageAudience = "Both";
        NewPackagePrice = "0";
        SelectedBillingCycle = "Monthly";
        PackageBenefitsText = string.Empty;
        IsPackageActive = true;
        PackageReason = string.Empty;
        PackageFormMessage = string.Empty;
        OnPropertyChanged(nameof(IsPackageEditing));
        OnPropertyChanged(nameof(PackageDialogTitle));
        IsPackageDialogOpen = true;
    }

    private void EditPackage(object? parameter)
    {
        if (parameter is not AdminServicePackage package)
            throw new ArgumentException("Gói dịch vụ cần chỉnh sửa không hợp lệ.", nameof(parameter));

        _editingPackage = package;
        NewPackageName = package.Name;
        SelectedPackageAudience = package.AppliesTo;
        NewPackagePrice = package.Price.ToString("0.##", CultureInfo.CurrentCulture);
        SelectedBillingCycle = package.BillingCycle;
        PackageBenefitsText = string.Join(Environment.NewLine, package.Benefits);
        IsPackageActive = package.IsActive;
        PackageReason = string.Empty;
        PackageFormMessage = string.Empty;
        OnPropertyChanged(nameof(IsPackageEditing));
        OnPropertyChanged(nameof(PackageDialogTitle));
        IsPackageDialogOpen = true;
    }

    private void ClosePackageDialog()
    {
        IsPackageDialogOpen = false;
        _editingPackage = null;
        PackageReason = string.Empty;
    }

    private async void SavePackage()
    {
        var name = NewPackageName.Trim();
        if (name.Length is < 2 or > 80)
        {
            PackageFormMessage = "Tên gói phải từ 2 đến 80 ký tự.";
            return;
        }

        if (Packages.Any(package =>
                package.Name.Equals(name, StringComparison.OrdinalIgnoreCase) &&
                package.Id != _editingPackage?.Id))
        {
            PackageFormMessage = "Tên gói đã tồn tại.";
            return;
        }

        if (!decimal.TryParse(NewPackagePrice, NumberStyles.Number,
                CultureInfo.CurrentCulture, out var price) || price < 0)
        {
            PackageFormMessage = "Giá gói phải là số hợp lệ và không âm.";
            return;
        }

        var benefits = PackageBenefitsText
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(benefit => benefit.Trim())
            .Where(benefit => benefit.Length > 0)
            .ToArray();
        if (benefits.Length > 10 || benefits.Any(benefit => benefit.Length > 100))
        {
            PackageFormMessage = "Nhập tối đa 10 quyền lợi, mỗi quyền lợi tối đa 100 ký tự.";
            return;
        }

        var reason = PackageReason.Trim();
        if (reason.Length is < 1 or > 500)
        {
            PackageFormMessage = "Lý do bắt buộc và không được vượt quá 500 ký tự.";
            return;
        }

        if (SelectedPackageAudience != "Both" || benefits.Length > 0)
        {
            PackageFormMessage =
                "API gói dịch vụ hiện chỉ lưu tên, giá, chu kỳ và trạng thái; phạm vi và quyền lợi chưa được hỗ trợ.";
            return;
        }

        if (_editingPackage is not null &&
            _workspace.Assignments.Any(assignment =>
                assignment.PackageId == _editingPackage.Id &&
                !AppliesToOrganization(SelectedPackageAudience, assignment.OrganizationType)))
        {
            PackageFormMessage = "Không thể đổi phạm vi áp dụng vì gói đang được gán cho tổ chức không tương thích.";
            return;
        }

        try
        {
            AdminServicePackage saved;
            if (_editingPackage is null)
            {
                var created = await AdminApiSupport.PostDataAsync<AdminApiSupport.ServicePackageDto>(
                    "admin/service-packages",
                    new
                    {
                        Name = name,
                        Description = string.Empty,
                        Price = price,
                        BillingPeriod = SelectedBillingCycle,
                        IsActive = IsPackageActive
                    });
                if (!IsPackageActive)
                    await SetPackageActiveAsync(created.Id, false);
                saved = ToPackage(created);
                StatusMessage = $"Đã tạo gói {saved.Name} qua API.";
            }
            else
            {
                var updated = await AdminApiSupport.PatchDataAsync<AdminApiSupport.ServicePackageDto>(
                    $"admin/service-packages/{_editingPackage.Id}",
                    new
                    {
                        Name = name,
                        Description = string.Empty,
                        Price = price,
                        BillingPeriod = SelectedBillingCycle,
                        IsActive = IsPackageActive
                    });
                if (_editingPackage.IsActive != IsPackageActive)
                    await SetPackageActiveAsync(_editingPackage.Id, IsPackageActive);
                saved = ToPackage(updated);
                StatusMessage = $"Đã cập nhật gói {saved.Name} qua API.";
            }
            await LoadPackagesAsync();
            ClosePackageDialog();
        }
        catch (Exception exception)
        {
            PackageFormMessage = $"Không thể lưu gói qua API: {exception.Message}";
        }
    }

    private void OpenAssignment(object? parameter)
    {
        if (parameter is not AdminOrganizationPackageAssignment assignment)
            throw new ArgumentException("Tổ chức cần gán gói không hợp lệ.", nameof(parameter));

        SelectedAssignment = assignment;
        AssignmentMessage = "API chưa có endpoint gán/cập nhật gói cho tổ chức; không thể lưu thay đổi.";
        IsAssignmentDialogOpen = true;
    }

    private void CloseAssignmentDialog()
    {
        IsAssignmentDialogOpen = false;
        AssignmentReason = string.Empty;
        SelectedAssignment = null;
    }

    private void SaveAssignment()
    {
        AssignmentMessage = "API chưa có endpoint gán/cập nhật gói cho tổ chức; không có thay đổi nào được lưu.";
    }

    private static bool AppliesToOrganization(string packageAudience, string organizationType) =>
        packageAudience == "Both" || packageAudience == organizationType;

    private async Task LoadPackagesAsync()
    {
        try
        {
            var activeTask = AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.ServicePackageDto>>(
                "admin/service-packages?active=true&page=1&pageSize=100");
            var inactiveTask = AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.ServicePackageDto>>(
                "admin/service-packages?active=false&page=1&pageSize=100");
            var assignmentsTask = AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.PackageAssignmentDto>>(
                "admin/service-package-assignments?page=1&pageSize=100");
            await Task.WhenAll(activeTask, inactiveTask, assignmentsTask);
            _workspace.Packages.Clear();
            foreach (var package in activeTask.Result.Items.Concat(inactiveTask.Result.Items))
                _workspace.Packages.Add(ToPackage(package));
            _workspace.Assignments.Clear();
            foreach (var assignment in assignmentsTask.Result.Items)
            {
                _workspace.Assignments.Add(new AdminOrganizationPackageAssignment(
                    assignment.OrganizationId,
                    assignment.OrganizationName,
                    assignment.OrganizationType,
                    Guid.Empty,
                    assignment.MembershipPackage,
                    assignment.Status));
            }
            DataNotice =
                "Đã tải gói dịch vụ và phân công hiện tại từ API. API không trả phạm vi/quyền lợi, mã gói trong phân công hoặc lý do kiểm toán.";
        }
        catch (Exception exception)
        {
            _workspace.Packages.Clear();
            _workspace.Assignments.Clear();
            DataNotice = $"Không thể tải gói dịch vụ từ API: {exception.Message}";
        }
    }

    private async Task SetPackageActiveAsync(Guid packageId, bool isActive)
    {
        await AdminApiSupport.PatchDataAsync<AdminApiSupport.ServicePackageDto>(
            $"admin/service-packages/{packageId}/active", new { IsActive = isActive });
    }

    private static AdminServicePackage ToPackage(AdminApiSupport.ServicePackageDto package) =>
        new(package.Id, package.Name, "Both", package.Price, package.BillingPeriod,
            Array.Empty<string>(), package.IsActive);
}
