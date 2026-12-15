using System.Collections.ObjectModel;
using System.Net.Http;
using System.Net.Mail;
using System.Windows.Input;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolInformationViewModel : ViewModelBase
{
    private readonly Guid _currentUserId;
    private readonly Guid _schoolId;
    private SchoolInformation? _school;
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

    public SchoolInformationViewModel(Guid currentUserId, Guid schoolId)
    {
        if (currentUserId == Guid.Empty)
            throw new ArgumentException("Tài khoản hiện tại không hợp lệ.", nameof(currentUserId));
        if (schoolId == Guid.Empty)
            throw new ArgumentException("Nhà trường hiện tại không hợp lệ.", nameof(schoolId));

        _currentUserId = currentUserId;
        _schoolId = schoolId;
        Details = [];
        LoadCommand = new AsyncRelayCommand(LoadAsync, () => !IsLoading);
        EditSchoolCommand = new RelayCommand(_ => OpenEditDialog(), _ => CanManageSchoolInformation);
        SaveSchoolCommand = new AsyncRelayCommand(SaveSchoolAsync);
        CloseEditDialogCommand = new RelayCommand(_ => CloseEditDialog());
    }

    public SchoolInformation? School
    {
        get => _school;
        private set
        {
            if (SetProperty(ref _school, value))
            {
                OnPropertyChanged(nameof(CanManageSchoolInformation));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public ObservableCollection<SchoolInformationDetail> Details { get; }
    public Guid AccountId => _currentUserId;
    public Guid OrganizationId => _schoolId;
    public bool CanManageSchoolInformation => School is not null;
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
    public string AccessNotice => "TaskMind API sẽ xác thực quyền cập nhật hồ sơ nhà trường.";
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
    public RelayCommand EditSchoolCommand { get; }
    public AsyncRelayCommand SaveSchoolCommand { get; }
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
            School = Map(await TaskMindApiClient.Shared.GetSchoolAsync(_schoolId));
            RefreshDetails();
            _isLoaded = true;
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            ErrorMessage = $"Không thể tải thông tin nhà trường: {exception.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void OpenEditDialog()
    {
        if (!CanManageSchoolInformation || School is null)
            return;

        EditedName = School.Name;
        EditedField = School.Field;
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
        if (School is null)
        {
            EditMessage = "Chưa tải được thông tin nhà trường.";
            return;
        }

        if (new[]
            {
                EditedName, EditedField, EditedEmail, EditedPhone,
                EditedStreet, EditedCity, EditedCountry
            }.Any(string.IsNullOrWhiteSpace))
        {
            EditMessage = "Vui lòng nhập đầy đủ tên, lĩnh vực và thông tin liên hệ của nhà trường.";
            return;
        }

        if (!MailAddress.TryCreate(EditedEmail.Trim(), out var parsedEmail) ||
            !string.Equals(parsedEmail.Address, EditedEmail.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            EditMessage = "Email nhà trường không hợp lệ.";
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
            await TaskMindApiClient.Shared.UpdateSchoolAsync(_schoolId, update);
            School = School with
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
            StatusMessage = "Đã cập nhật thông tin nhà trường.";
            CloseEditDialog();
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            EditMessage = $"Không thể cập nhật thông tin nhà trường: {exception.Message}";
        }
    }

    private void RefreshDetails()
    {
        Details.Clear();
        if (School is null)
            return;

        Details.Add(new("Lĩnh vực", School.Field));
        Details.Add(new("Email liên hệ", School.Email));
        Details.Add(new("Số điện thoại", School.Phone));
        Details.Add(new("Địa chỉ", School.Street));
        Details.Add(new("Thành phố", School.City));
        Details.Add(new("Quốc gia", School.Country));
        Details.Add(new("Gói hợp tác", School.MembershipPackage));
    }

    private static SchoolInformation Map(TaskMindApiClient.OrganizationResponse response) =>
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
