using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyInformationViewModel : ViewModelBase
{
    public static readonly Guid DemoInitialAdminUserId =
        Guid.Parse("8c0d8838-1c50-4fa2-866a-89a09e2c6e10");

    private readonly Guid _currentUserId;
    private CompanyInformation _company;
    private string _editedName = string.Empty;
    private string _editedField = string.Empty;
    private string _editedEmail = string.Empty;
    private string _editedPhone = string.Empty;
    private string _editedStreet = string.Empty;
    private string _editedCity = string.Empty;
    private string _editedCountry = string.Empty;
    private string _editMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isEditDialogOpen;
    private readonly Guid? _companyId = CompanyApiContext.CompanyId;
    private string _dataNotice = "Đang tải dữ liệu từ API...";

    public CompanyInformationViewModel(Guid currentUserId)
    {
        if (currentUserId == Guid.Empty)
            throw new ArgumentException("Tài khoản hiện tại không hợp lệ.", nameof(currentUserId));

        _currentUserId = currentUserId;
        _company = new CompanyInformation(
            currentUserId, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
            string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);

        Details = [];
        RefreshDetails();
        EditCompanyCommand = new RelayCommand(_ => OpenEditDialog(), _ => CanManageCompanyInformation);
        SaveCompanyCommand = new AsyncRelayCommand(SaveCompanyAsync);
        CloseEditDialogCommand = new RelayCommand(_ => CloseEditDialog());
        _ = LoadAsync();
    }

    public CompanyInformation Company
    {
        get => _company;
        private set => SetProperty(ref _company, value);
    }

    public ObservableCollection<CompanyManagementDetail> Details { get; }
    public bool CanManageCompanyInformation => _currentUserId == Company.RequestedByUserId;
    public bool IsReadOnly => !CanManageCompanyInformation;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public string AccessNotice => CanManageCompanyInformation
        ? "Bạn là quản trị viên khởi tạo ban đầu và có quyền cập nhật hồ sơ công ty."
        : "Chỉ quản trị viên khởi tạo ban đầu của công ty mới được cập nhật hồ sơ này.";
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

    public string EditedName
    {
        get => _editedName;
        set => SetProperty(ref _editedName, value);
    }

    public string EditedField
    {
        get => _editedField;
        set => SetProperty(ref _editedField, value);
    }

    public string EditedEmail
    {
        get => _editedEmail;
        set => SetProperty(ref _editedEmail, value);
    }

    public string EditedPhone
    {
        get => _editedPhone;
        set => SetProperty(ref _editedPhone, value);
    }

    public string EditedStreet
    {
        get => _editedStreet;
        set => SetProperty(ref _editedStreet, value);
    }

    public string EditedCity
    {
        get => _editedCity;
        set => SetProperty(ref _editedCity, value);
    }

    public string EditedCountry
    {
        get => _editedCountry;
        set => SetProperty(ref _editedCountry, value);
    }

    public string EditMessage
    {
        get => _editMessage;
        private set => SetProperty(ref _editMessage, value);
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

    public bool IsEditDialogOpen
    {
        get => _isEditDialogOpen;
        private set => SetProperty(ref _isEditDialogOpen, value);
    }

    public RelayCommand EditCompanyCommand { get; }
    public AsyncRelayCommand SaveCompanyCommand { get; }
    public RelayCommand CloseEditDialogCommand { get; }

    private void OpenEditDialog()
    {
        if (!CanManageCompanyInformation)
            return;

        EditedName = Company.Name;
        EditedField = Company.Field;
        EditedEmail = Company.Email;
        EditedPhone = Company.Phone;
        EditedStreet = Company.Street;
        EditedCity = Company.City;
        EditedCountry = Company.Country;
        EditMessage = string.Empty;
        IsEditDialogOpen = true;
    }

    private async Task LoadAsync()
    {
        if (_companyId is not { } companyId)
        {
            DataNotice = "Không tìm thấy mã công ty trong phiên đăng nhập.";
            return;
        }

        try
        {
            var result = await CompanyApiContext.GetRequiredAsync<OrganizationResponse>(
                $"companies/{companyId:D}/information");
            Company = Company with { Name = result.Name, Email = result.Email, Phone = result.Phone,
                OperatingStatus = result.Status };
            RefreshDetails();
            DataNotice = "DỮ LIỆU TỪ API · API không trả mã số thuế, lĩnh vực, địa chỉ, gói thành viên hoặc ngày tham gia.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DataNotice = exception.Message;
        }
    }

    private async Task SaveCompanyAsync()
    {
        if (!CanManageCompanyInformation)
        {
            EditMessage = AccessNotice;
            return;
        }
        if (new[]
            {
                EditedName, EditedField, EditedEmail, EditedPhone,
                EditedStreet, EditedCity, EditedCountry
            }.Any(string.IsNullOrWhiteSpace))
        {
            EditMessage = "Vui lòng nhập đầy đủ tên, lĩnh vực và thông tin liên hệ của công ty.";
            return;
        }
        if (!System.Net.Mail.MailAddress.TryCreate(EditedEmail.Trim(), out var parsedEmail) ||
            !string.Equals(parsedEmail.Address, EditedEmail.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            EditMessage = "Email công ty không hợp lệ.";
            return;
        }
        if (!string.Equals(EditedField.Trim(), Company.Field, StringComparison.Ordinal))
        {
            EditMessage = "API thông tin công ty hiện không hỗ trợ cập nhật lĩnh vực. Hãy giữ nguyên lĩnh vực để lưu các trường còn lại.";
            return;
        }

        if (_companyId is not { } companyId)
        {
            EditMessage = "Không tìm thấy mã công ty trong phiên đăng nhập.";
            return;
        }

        try
        {
            var result = await CompanyApiContext.PatchRequiredAsync<OrganizationResponse>(
                $"companies/{companyId:D}/information",
                new
                {
                    Name = EditedName.Trim(),
                    Email = parsedEmail.Address,
                    Phone = EditedPhone.Trim(),
                    Address = string.Join(", ", new[] { EditedStreet.Trim(), EditedCity.Trim(), EditedCountry.Trim() }
                        .Where(part => !string.IsNullOrWhiteSpace(part))),
                    Description = string.Empty
                });
            Company = Company with
            {
                Name = result.Name,
                Email = result.Email,
                Phone = result.Phone,
                Street = EditedStreet.Trim(),
                City = EditedCity.Trim(),
                Country = EditedCountry.Trim(),
                OperatingStatus = result.Status
            };
            RefreshDetails();
            StatusMessage = "Đã cập nhật thông tin công ty.";
            DataNotice = "DỮ LIỆU TỪ API · API không trả lĩnh vực và địa chỉ khi tải hồ sơ.";
            CloseEditDialog();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            EditMessage = exception.Message;
        }
    }

    private void RefreshDetails()
    {
        Details.Clear();
        Details.Add(new("Mã số thuế", Company.TaxCode));
        Details.Add(new("Lĩnh vực", Company.Field));
        Details.Add(new("Email liên hệ", Company.Email));
        Details.Add(new("Số điện thoại", Company.Phone));
        Details.Add(new("Địa chỉ", Company.Street));
        Details.Add(new("Thành phố", Company.City));
        Details.Add(new("Quốc gia", Company.Country));
        Details.Add(new("Gói thành viên", Company.MembershipPackage));
        Details.Add(new("Ngày tham gia", Company.JoinDate));
    }

    private void CloseEditDialog()
    {
        IsEditDialogOpen = false;
        EditMessage = string.Empty;
    }

    private sealed record OrganizationResponse(
        Guid Id, string Name, string OrganizationType, string Email, string Phone, string Status);
}
