using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Companies;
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

    public CompanyInformationViewModel(Guid currentUserId)
    {
        if (currentUserId == Guid.Empty)
            throw new ArgumentException("Tài khoản hiện tại không hợp lệ.", nameof(currentUserId));

        _currentUserId = currentUserId;
        _company = new CompanyInformation(
            DemoInitialAdminUserId,
            "Công ty Cổ phần Sao Mai",
            "0312345678",
            "Công nghệ thông tin và giáo dục",
            "contact@saomai.vn",
            "028 3822 1234",
            "123 Nguyễn Huệ",
            "Quận 1, TP. Hồ Chí Minh",
            "Việt Nam",
            "Business",
            "12/04/2025",
            "Đã xác minh",
            "Đang hoạt động");

        Details = [];
        RefreshDetails();
        EditCompanyCommand = new RelayCommand(_ => OpenEditDialog(), _ => CanManageCompanyInformation);
        SaveCompanyCommand = new RelayCommand(_ => SaveCompany());
        CloseEditDialogCommand = new RelayCommand(_ => CloseEditDialog());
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
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";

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
    public RelayCommand SaveCompanyCommand { get; }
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

    private void SaveCompany()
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

        Company = Company with
        {
            Name = EditedName.Trim(),
            Field = EditedField.Trim(),
            Email = parsedEmail.Address,
            Phone = EditedPhone.Trim(),
            Street = EditedStreet.Trim(),
            City = EditedCity.Trim(),
            Country = EditedCountry.Trim()
        };
        RefreshDetails();
        StatusMessage = "Đã cập nhật thông tin công ty trong bản xem trước.";
        CloseEditDialog();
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
}
