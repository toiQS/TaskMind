using System.Collections.ObjectModel;
using System.Net.Mail;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolInformationViewModel : ViewModelBase
{
    private readonly Guid _currentUserId;
    private SchoolInformation _school;
    private string _editedName = string.Empty;
    private string _editedSchoolCode = string.Empty;
    private string _editedEducationLevel = string.Empty;
    private string _editedEmail = string.Empty;
    private string _editedPhone = string.Empty;
    private string _editedStreet = string.Empty;
    private string _editedCity = string.Empty;
    private string _editedCountry = string.Empty;
    private string _editMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isEditDialogOpen;

    public SchoolInformationViewModel(Guid currentUserId)
    {
        if (currentUserId == Guid.Empty)
            throw new ArgumentException("Tài khoản hiện tại không hợp lệ.", nameof(currentUserId));

        _currentUserId = currentUserId;
        _school = new SchoolInformation(
            SchoolDashboardViewModel.DemoInitialAdminUserId,
            "Trường Công nghệ TaskMind",
            "TM-2026-001",
            "Đào tạo nghề và công nghệ thông tin",
            "contact@taskmind.edu.vn",
            "028 3822 1234",
            "123 Nguyễn Huệ",
            "Quận 1, TP. Hồ Chí Minh",
            "Việt Nam",
            "Đối tác giáo dục",
            "12/04/2025",
            "Đã xác minh",
            "Đang hoạt động");

        Details = [];
        RefreshDetails();
        EditSchoolCommand = new RelayCommand(_ => OpenEditDialog(), _ => CanManageSchoolInformation);
        SaveSchoolCommand = new RelayCommand(_ => _ = SaveSchoolAsync());
        CloseEditDialogCommand = new RelayCommand(_ => CloseEditDialog());
        _ = LoadAsync();
    }

    public SchoolInformation School
    {
        get => _school;
        private set => SetProperty(ref _school, value);
    }

    public ObservableCollection<SchoolInformationDetail> Details { get; }
    public bool CanManageSchoolInformation =>
        ApiServices.OrganizationId is not null || _currentUserId == School.RequestedByUserId;
    public bool IsReadOnly => !CanManageSchoolInformation;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public string AccessNotice => CanManageSchoolInformation
        ? "Bạn là quản trị viên khởi tạo ban đầu và có quyền cập nhật hồ sơ nhà trường."
        : "Chỉ quản trị viên khởi tạo ban đầu của nhà trường mới được cập nhật hồ sơ này.";
    public string DataNotice { get; private set; } = "Đang tải hồ sơ trường từ API...";

    public string EditedName { get => _editedName; set => SetProperty(ref _editedName, value); }
    public string EditedSchoolCode { get => _editedSchoolCode; set => SetProperty(ref _editedSchoolCode, value); }
    public string EditedEducationLevel { get => _editedEducationLevel; set => SetProperty(ref _editedEducationLevel, value); }
    public string EditedEmail { get => _editedEmail; set => SetProperty(ref _editedEmail, value); }
    public string EditedPhone { get => _editedPhone; set => SetProperty(ref _editedPhone, value); }
    public string EditedStreet { get => _editedStreet; set => SetProperty(ref _editedStreet, value); }
    public string EditedCity { get => _editedCity; set => SetProperty(ref _editedCity, value); }
    public string EditedCountry { get => _editedCountry; set => SetProperty(ref _editedCountry, value); }
    public string EditMessage { get => _editMessage; private set => SetProperty(ref _editMessage, value); }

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

    public RelayCommand EditSchoolCommand { get; }
    public RelayCommand SaveSchoolCommand { get; }
    public RelayCommand CloseEditDialogCommand { get; }

    private void OpenEditDialog()
    {
        if (!CanManageSchoolInformation)
            return;

        EditedName = School.Name;
        EditedSchoolCode = School.SchoolCode;
        EditedEducationLevel = School.EducationLevel;
        EditedEmail = School.Email;
        EditedPhone = School.Phone;
        EditedStreet = School.Street;
        EditedCity = School.City;
        EditedCountry = School.Country;
        EditMessage = string.Empty;
        IsEditDialogOpen = true;
    }

    private async Task SaveSchoolAsync()
    {
        if (!CanManageSchoolInformation)
        {
            EditMessage = AccessNotice;
            return;
        }

        if (new[]
            {
                EditedName, EditedSchoolCode, EditedEducationLevel, EditedEmail,
                EditedPhone, EditedStreet, EditedCity, EditedCountry
            }.Any(string.IsNullOrWhiteSpace))
        {
            EditMessage = "Vui lòng nhập đầy đủ tên, mã trường, thông tin đào tạo và thông tin liên hệ.";
            return;
        }

        if (!MailAddress.TryCreate(EditedEmail.Trim(), out var parsedEmail) ||
            !string.Equals(parsedEmail.Address, EditedEmail.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            EditMessage = "Email nhà trường không hợp lệ.";
            return;
        }

        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            EditMessage = "Không thể lưu: phiên đăng nhập chưa có organizationId của trường.";
            return;
        }

        var response = await ApiServices.Shared.PatchAsync<OrganizationResponse>(
            $"schools/{schoolId}/information",
            new
            {
                name = EditedName.Trim(),
                email = parsedEmail.Address,
                phone = EditedPhone.Trim(),
                address = string.Join(", ", new[] { EditedStreet.Trim(), EditedCity.Trim(), EditedCountry.Trim() }.Where(value => value.Length > 0)),
                description = EditedEducationLevel.Trim()
            });
        if (!response.Succeeded || response.Data is null)
        {
            EditMessage = "Không thể cập nhật hồ sơ: " + response.Message;
            return;
        }

        School = School with
        {
            Name = response.Data.Name,
            SchoolCode = EditedSchoolCode.Trim(),
            EducationLevel = EditedEducationLevel.Trim(),
            Email = response.Data.Email,
            Phone = response.Data.Phone,
            Street = EditedStreet.Trim(),
            City = EditedCity.Trim(),
            Country = EditedCountry.Trim()
        };
        RefreshDetails();
        StatusMessage = "Đã cập nhật thông tin nhà trường qua API.";
        DataNotice = "DỮ LIỆU HỒ SƠ TỪ API";
        OnPropertyChanged(nameof(DataNotice));
        CloseEditDialog();
    }

    private void RefreshDetails()
    {
        Details.Clear();
        Details.Add(new("Mã trường", School.SchoolCode));
        Details.Add(new("Thông tin đào tạo", School.EducationLevel));
        Details.Add(new("Email liên hệ", School.Email));
        Details.Add(new("Số điện thoại", School.Phone));
        Details.Add(new("Địa chỉ", School.Street));
        Details.Add(new("Thành phố", School.City));
        Details.Add(new("Quốc gia", School.Country));
        Details.Add(new("Gói hợp tác", School.MembershipPackage));
        Details.Add(new("Ngày tham gia", School.JoinDate));
    }

    private void CloseEditDialog()
    {
        IsEditDialogOpen = false;
        EditMessage = string.Empty;
    }

    public sealed record OrganizationResponse(
        Guid Id,
        string Name,
        string OrganizationType,
        string Email,
        string Phone,
        string Status);

    private async Task LoadAsync()
    {
        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            DataNotice = "Không thể tải hồ sơ: phiên đăng nhập chưa có organizationId của trường.";
            OnPropertyChanged(nameof(DataNotice));
            return;
        }

        var response = await ApiServices.Shared.GetAsync<OrganizationResponse>($"schools/{schoolId}/information");
        if (!response.Succeeded || response.Data is null)
        {
            DataNotice = "KHÔNG THỂ TẢI API: " + response.Message;
            OnPropertyChanged(nameof(DataNotice));
            return;
        }

        var data = response.Data;
        School = School with
        {
            Name = data.Name,
            Email = data.Email,
            Phone = data.Phone,
            OperatingStatus = data.Status
        };
        RefreshDetails();
        DataNotice = "DỮ LIỆU HỒ SƠ TỪ API";
        OnPropertyChanged(nameof(DataNotice));
    }
}
