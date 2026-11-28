using System.Collections.ObjectModel;
using System.Globalization;
using TaskMind.Apps.Models.Admins;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed record AdminPackageOption(string Value, string Label);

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
    private string _selectedAssignmentPackageId = string.Empty;
    private string _assignmentReason = string.Empty;
    private string _assignmentMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isPackageDialogOpen;
    private bool _isAssignmentDialogOpen;
    private bool _isAssignmentsTabSelected;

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
    public string DataNotice =>
        "DỮ LIỆU MẪU · Chưa kết nối API. Các thay đổi chỉ có hiệu lực trong phiên xem trước.";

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

    public string SelectedAssignmentPackageId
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

    private void SavePackage()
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
        if (benefits.Length is < 1 or > 10 || benefits.Any(benefit => benefit.Length > 100))
        {
            PackageFormMessage = "Nhập từ 1 đến 10 quyền lợi, mỗi quyền lợi tối đa 100 ký tự.";
            return;
        }

        var reason = PackageReason.Trim();
        if (reason.Length is < 1 or > 500)
        {
            PackageFormMessage = "Lý do bắt buộc và không được vượt quá 500 ký tự.";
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

        if (_editingPackage is null)
        {
            var createdPackage = new AdminServicePackage(
                $"PKG-PREVIEW-{Guid.NewGuid():N}",
                name,
                SelectedPackageAudience,
                price,
                SelectedBillingCycle,
                benefits,
                IsPackageActive);
            Packages.Add(createdPackage);
            _workspace.AuditEntries.Add(new(
                DateTime.UtcNow, "Tạo gói dịch vụ", createdPackage.Name, reason));
            StatusMessage = $"Đã tạo gói {createdPackage.Name} trong phiên xem trước.";
        }
        else
        {
            var updatedPackage = _editingPackage with
            {
                Name = name,
                AppliesTo = SelectedPackageAudience,
                Price = price,
                BillingCycle = SelectedBillingCycle,
                Benefits = benefits,
                IsActive = IsPackageActive
            };
            _workspace.UpdatePackage(updatedPackage);
            _workspace.AuditEntries.Add(new(
                DateTime.UtcNow, "Cập nhật gói dịch vụ", updatedPackage.Name, reason));
            StatusMessage = $"Đã cập nhật gói {updatedPackage.Name} trong phiên xem trước.";
        }

        ClosePackageDialog();
    }

    private void OpenAssignment(object? parameter)
    {
        if (parameter is not AdminOrganizationPackageAssignment assignment)
            throw new ArgumentException("Tổ chức cần gán gói không hợp lệ.", nameof(parameter));

        SelectedAssignment = assignment;
        var availablePackages = AvailablePackages.ToArray();
        SelectedAssignmentPackageId = availablePackages.Any(package => package.Id == assignment.PackageId)
            ? assignment.PackageId
            : availablePackages.FirstOrDefault()?.Id ?? string.Empty;
        AssignmentReason = string.Empty;
        AssignmentMessage = string.Empty;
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
        if (SelectedAssignment is null)
            throw new InvalidOperationException("Chưa chọn tổ chức cần gán gói.");

        var package = AvailablePackages.FirstOrDefault(item => item.Id == SelectedAssignmentPackageId);
        if (package is null)
        {
            AssignmentMessage = "Vui lòng chọn gói đang hoạt động và phù hợp với loại tổ chức.";
            return;
        }

        var reason = AssignmentReason.Trim();
        if (reason.Length is < 1 or > 500)
        {
            AssignmentMessage = "Lý do bắt buộc và không được vượt quá 500 ký tự.";
            return;
        }

        var updatedAssignment = SelectedAssignment with
        {
            PackageId = package.Id,
            PackageName = package.Name,
            LastActionReason = reason
        };
        _workspace.UpdateAssignment(updatedAssignment);
        _workspace.AuditEntries.Add(new(
            DateTime.UtcNow, "Gán gói dịch vụ",
            $"{updatedAssignment.Name} · {package.Name}", reason));
        StatusMessage =
            $"Đã gán gói {package.Name} cho {updatedAssignment.Name} trong phiên xem trước.";
        CloseAssignmentDialog();
    }

    private static bool AppliesToOrganization(string packageAudience, string organizationType) =>
        packageAudience == "Both" || packageAudience == organizationType;
}
