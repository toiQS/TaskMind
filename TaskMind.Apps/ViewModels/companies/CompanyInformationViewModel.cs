using System.Collections.ObjectModel;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Windows.Input;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyInformationViewModel : ViewModelBase
{
    public static readonly Guid DemoInitialAdminUserId =
        Guid.Parse("8c0d8838-1c50-4fa2-866a-89a09e2c6e10");

    private readonly Guid _currentUserId;
    private readonly Guid _companyId;
    private CompanyInformation? _company;
    private string _editedName = string.Empty;
    private string _editedField = string.Empty;
    private string _editedEmail = string.Empty;
    private string _editedPhone = string.Empty;
    private string _editedStreet = string.Empty;
    private string _editedCity = string.Empty;
    private string _editedCountry = string.Empty;
    private string _editMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private string _errorMessage = string.Empty;
    private bool _isEditDialogOpen;
    private bool _isLoading;
    private bool _isLoaded;

    public CompanyInformationViewModel(Guid currentUserId, Guid companyId)
    {
        if (currentUserId == Guid.Empty)
            throw new ArgumentException("Tài khoản hiện tại không hợp lệ.", nameof(currentUserId));
        if (companyId == Guid.Empty)
            throw new ArgumentException("Công ty hiện tại không hợp lệ.", nameof(companyId));

        _currentUserId = currentUserId;
        _companyId = companyId;
        Details = [];
        LoadCommand = new AsyncRelayCommand(LoadAsync, () => !IsLoading);
        EditCompanyCommand = new RelayCommand(_ => OpenEditDialog(), _ => CanManageCompanyInformation);
        SaveCompanyCommand = new AsyncRelayCommand(SaveCompanyAsync);
        CloseEditDialogCommand = new RelayCommand(_ => CloseEditDialog());
    }

    public CompanyInformation? Company
    {
        get => _company;
        private set
        {
            if (SetProperty(ref _company, value))
            {
                OnPropertyChanged(nameof(CanManageCompanyInformation));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public ObservableCollection<CompanyManagementDetail> Details { get; }
    public Guid AccountId => _currentUserId;
    public Guid OrganizationId => _companyId;
    public bool CanManageCompanyInformation => Company is not null;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
    public string AccessNotice => "TaskMind API sẽ xác thực quyền cập nhật hồ sơ công ty.";
    public string DataNotice => "DỮ LIỆU ĐƯỢC TẢI TỪ TASKMIND API";

    public string EditedName { get => _editedName; set => SetProperty(ref _editedName, value); }
    public string EditedField { get => _editedField; set => SetProperty(ref _editedField, value); }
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

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
                OnPropertyChanged(nameof(HasError));
        }
    }

    public bool IsEditDialogOpen
    {
        get => _isEditDialogOpen;
        private set => SetProperty(ref _isEditDialogOpen, value);
    }

    public AsyncRelayCommand LoadCommand { get; }
    public RelayCommand EditCompanyCommand { get; }
    public AsyncRelayCommand SaveCompanyCommand { get; }
    public RelayCommand CloseEditDialogCommand { get; }

    public async Task LoadAsync()
    {
        if (_isLoaded || IsLoading)
            return;

        IsLoading = true;
        StatusMessage = string.Empty;
        ErrorMessage = string.Empty;
        try
        {
            Company = Map(await TaskMindApiClient.Shared.GetCompanyAsync(_companyId));
            RefreshDetails();
            _isLoaded = true;
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            ErrorMessage = $"Không thể tải thông tin công ty: {exception.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void OpenEditDialog()
    {
        if (!CanManageCompanyInformation || Company is null)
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

    private async Task SaveCompanyAsync()
    {
        if (Company is null)
        {
            EditMessage = "Chưa tải được thông tin công ty.";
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
        if (!MailAddress.TryCreate(EditedEmail.Trim(), out var parsedEmail) ||
            !string.Equals(parsedEmail.Address, EditedEmail.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            EditMessage = "Email công ty không hợp lệ.";
            return;
        }

        var update = new TaskMindApiClient.OrganizationUpdateRequest(
            EditedName.Trim(),
            EditedField.Trim(),
            parsedEmail.Address,
            EditedPhone.Trim(),
            new TaskMindApiClient.OrganizationAddressResponse(
                EditedStreet.Trim(),
                EditedCity.Trim(),
                EditedCountry.Trim()));
        try
        {
            await TaskMindApiClient.Shared.UpdateCompanyAsync(_companyId, update);
            Company = Company with
            {
                Name = update.Name,
                Field = update.Field,
                Email = update.Email,
                Phone = update.Phone,
                Street = update.Address.Street,
                City = update.Address.City,
                Country = update.Address.Country
            };
            RefreshDetails();
            ErrorMessage = string.Empty;
            StatusMessage = "Đã cập nhật thông tin công ty.";
            CloseEditDialog();
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            EditMessage = $"Không thể cập nhật thông tin công ty: {exception.Message}";
        }
    }

    private void RefreshDetails()
    {
        Details.Clear();
        if (Company is null)
            return;

        Details.Add(new("Lĩnh vực", Company.Field));
        Details.Add(new("Email liên hệ", Company.Email));
        Details.Add(new("Số điện thoại", Company.Phone));
        Details.Add(new("Địa chỉ", Company.Street));
        Details.Add(new("Thành phố", Company.City));
        Details.Add(new("Quốc gia", Company.Country));
        Details.Add(new("Gói thành viên", Company.MembershipPackage));
    }

    private static CompanyInformation Map(TaskMindApiClient.OrganizationResponse response) =>
        new(
            response.Id,
            response.Name,
            response.Field,
            response.Email,
            response.Phone,
            response.Address.Street,
            response.Address.City,
            response.Address.Country,
            response.MembershipPackage);

    private static bool IsApiFailure(Exception exception) =>
        exception is TaskMindApiException or HttpRequestException or TaskCanceledException or
            InvalidOperationException or ArgumentException or System.Security.Cryptography.CryptographicException;

    private void CloseEditDialog()
    {
        IsEditDialogOpen = false;
        EditMessage = string.Empty;
    }
}
