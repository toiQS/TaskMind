using System.Collections.ObjectModel;
using System.Globalization;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Admins;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public class AdminWorkflowViewModel : ViewModelBase
{
    private readonly AdminWorkflowCreationMode _creationMode;
    private AdminWorkflowItem? _selectedItem;
    private string _selectedAction = string.Empty;
    private string _actionReason = string.Empty;
    private string _actionSupplement = string.Empty;
    private string _actionMessage = string.Empty;
    private bool _isActionDialogOpen;
    private bool _isCreateDialogOpen;
    private bool _isDetailsDialogOpen;
    private string _newItemName = string.Empty;
    private string _newItemAmount = string.Empty;
    private string _createReason = string.Empty;
    private string _createMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private string _selectedCreateOption = string.Empty;
    private string _selectedGroup = string.Empty;
    private string _dataNotice;

    protected AdminWorkflowViewModel(
        string title,
        string description,
        IEnumerable<AdminWorkflowItem> items,
        AdminWorkflowCreationMode creationMode = AdminWorkflowCreationMode.None,
        IEnumerable<string>? createOptions = null,
        string createActionLabel = "",
        IEnumerable<string>? groupOptions = null)
    {
        Title = title;
        Description = description;
        _dataNotice = "Đang tải dữ liệu từ máy chủ…";
        Items = new ObservableCollection<AdminWorkflowItem>(items);
        _creationMode = creationMode;
        CreateOptions = new ObservableCollection<string>(createOptions ?? Array.Empty<string>());
        _selectedCreateOption = CreateOptions.FirstOrDefault() ?? string.Empty;
        GroupOptions = new ObservableCollection<string>(groupOptions ?? Array.Empty<string>());
        _selectedGroup = GroupOptions.FirstOrDefault() ?? string.Empty;

        Items.CollectionChanged += (_, _) => RefreshItems();
        OpenActionCommand = new RelayCommand(OpenAction, parameter =>
            parameter is AdminWorkflowItem { CanProcess: true });
        CloseActionDialogCommand = new RelayCommand(_ => CloseActionDialog());
        ConfirmActionCommand = new RelayCommand(_ => ConfirmAction());
        OpenCreateDialogCommand = new RelayCommand(_ => OpenCreateDialog());
        CloseCreateDialogCommand = new RelayCommand(_ => CloseCreateDialog());
        CreateItemCommand = new RelayCommand(_ => CreateItem());
        ShowDetailsCommand = new RelayCommand(ShowDetails);
        CloseDetailsCommand = new RelayCommand(_ => IsDetailsDialogOpen = false);
    }

    public string Title { get; }
    public string Description { get; }
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }
    public ObservableCollection<AdminWorkflowItem> Items { get; }
    public ObservableCollection<string> CreateOptions { get; }
    public ObservableCollection<string> GroupOptions { get; }
    public bool HasGroupOptions => GroupOptions.Count > 1;
    public string SelectedGroup
    {
        get => _selectedGroup;
        set
        {
            if (!SetProperty(ref _selectedGroup, value))
                return;

            OnPropertyChanged(nameof(OrderedItems));
            OnPropertyChanged(nameof(ItemCount));
            OnPropertyChanged(nameof(ActionableCount));
            OnPropertyChanged(nameof(HasNoItems));
            OnPropertyChanged(nameof(SummaryText));
        }
    }

    public int ItemCount => OrderedItems.Count();
    public int ActionableCount => OrderedItems.Count(item => item.CanProcess);
    public bool HasNoItems => !OrderedItems.Any();
    public virtual string SummaryText =>
        $"{ItemCount} mục · {ActionableCount} mục có thao tác quản trị khả dụng.";

    public bool CanCreateNew => _creationMode != AdminWorkflowCreationMode.None;
    public bool IsSkillCreation => _creationMode == AdminWorkflowCreationMode.Skill;
    public bool IsInvoiceCreation => _creationMode == AdminWorkflowCreationMode.SubscriptionInvoice;
    public string CreateActionLabel => _creationMode switch
    {
        AdminWorkflowCreationMode.Skill => "＋  Tạo kỹ năng",
        AdminWorkflowCreationMode.SubscriptionInvoice => "＋  Phát hành hóa đơn",
        _ => string.Empty
    };
    public string NewItemNameLabel => IsSkillCreation ? "Tên kỹ năng" : "Tên công ty/trường";
    public string CreateOptionLabel => IsSkillCreation ? "Danh mục kỹ năng" : "Nguồn hóa đơn";
    public string ActionSupplementLabel => _selectedAction switch
    {
        "Liên kết kỹ năng liên quan" => "Tên kỹ năng cần liên kết",
        "Đổi gói dịch vụ" => "Tên gói dịch vụ mới",
        "Yêu cầu bổ sung chứng từ" => "Chứng từ cần bổ sung / hướng dẫn",
        _ => string.Empty
    };
    public bool IsActionSupplementRequired => ActionSupplementLabel.Length > 0;
    public bool IsAnyDialogOpen => IsActionDialogOpen || IsCreateDialogOpen || IsDetailsDialogOpen;
    public virtual bool CanShowDetails => false;
    public virtual IReadOnlyList<DashboardMetric> DetailMetrics => Array.Empty<DashboardMetric>();
    public virtual string DetailDashboardTitle => "Tổng quan";
    public virtual string DetailDashboardDescription => string.Empty;

    public IEnumerable<AdminWorkflowItem> OrderedItems =>
        Items.Where(item => !HasGroupOptions ||
                            string.Equals(item.Group, SelectedGroup, StringComparison.Ordinal))
            .OrderBy(item => item.CanProcess ? 0 : 1)
            .ToArray();

    public AdminWorkflowItem? SelectedItem
    {
        get => _selectedItem;
        private set
        {
            if (SetProperty(ref _selectedItem, value))
                OnPropertyChanged(nameof(AvailableActions));
        }
    }

    public IReadOnlyList<string> AvailableActions =>
        SelectedItem?.AvailableActions ?? Array.Empty<string>();

    public string SelectedAction
    {
        get => _selectedAction;
        set
        {
            if (SetProperty(ref _selectedAction, value))
            {
                OnPropertyChanged(nameof(IsActionSupplementRequired));
                OnPropertyChanged(nameof(ActionSupplementLabel));
            }
        }
    }

    public string ActionReason
    {
        get => _actionReason;
        set => SetProperty(ref _actionReason, value);
    }

    public string ActionSupplement
    {
        get => _actionSupplement;
        set => SetProperty(ref _actionSupplement, value);
    }

    public string ActionMessage
    {
        get => _actionMessage;
        private set => SetProperty(ref _actionMessage, value);
    }

    public bool IsActionDialogOpen
    {
        get => _isActionDialogOpen;
        private set
        {
            if (SetProperty(ref _isActionDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public bool IsCreateDialogOpen
    {
        get => _isCreateDialogOpen;
        private set
        {
            if (SetProperty(ref _isCreateDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }
    public bool IsDetailsDialogOpen
    {
        get => _isDetailsDialogOpen;
        private set
        {
            if (SetProperty(ref _isDetailsDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public string NewItemName
    {
        get => _newItemName;
        set => SetProperty(ref _newItemName, value);
    }

    public string NewItemAmount
    {
        get => _newItemAmount;
        set => SetProperty(ref _newItemAmount, value);
    }

    public string CreateReason
    {
        get => _createReason;
        set => SetProperty(ref _createReason, value);
    }

    public string CreateMessage
    {
        get => _createMessage;
        private set => SetProperty(ref _createMessage, value);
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

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public string SelectedCreateOption
    {
        get => _selectedCreateOption;
        set => SetProperty(ref _selectedCreateOption, value);
    }

    public RelayCommand OpenActionCommand { get; }
    public RelayCommand CloseActionDialogCommand { get; }
    public RelayCommand ConfirmActionCommand { get; }
    public RelayCommand OpenCreateDialogCommand { get; }
    public RelayCommand CloseCreateDialogCommand { get; }
    public RelayCommand CreateItemCommand { get; }
    public RelayCommand ShowDetailsCommand { get; }
    public RelayCommand CloseDetailsCommand { get; }

    protected virtual AdminWorkflowItem ApplyWorkflowAction(
        AdminWorkflowItem item,
        string action,
        string reason,
        string supplement)
        => throw new InvalidOperationException("Thao tác này chưa được kết nối với API.");

    protected virtual Task<AdminWorkflowItem> ApplyWorkflowActionAsync(
        AdminWorkflowItem item,
        string action,
        string reason,
        string supplement) =>
        Task.FromException<AdminWorkflowItem>(
            new InvalidOperationException("Thao tác này chưa được kết nối với API."));

    protected virtual Task<AdminWorkflowItem?> PersistCreatedItemAsync(
        AdminWorkflowItem proposedItem,
        string reason) =>
        Task.FromResult<AdminWorkflowItem?>(proposedItem);

    protected virtual Task RefreshItemsAfterActionAsync() => Task.CompletedTask;

    protected virtual string? ValidateActionSupplement(
        AdminWorkflowItem item,
        string action,
        string supplement) => null;

    protected virtual bool TryCreateWorkflowItem(
        string name,
        string option,
        decimal? amount,
        string reason,
        out AdminWorkflowItem? item,
        out string error)
    {
        item = null;
        error = "Loại dữ liệu này chưa hỗ trợ tạo mới.";
        return false;
    }

    protected void SetStatusMessage(string message) => StatusMessage = message;
    protected void SetDataNotice(string message) => DataNotice = message;

    protected void ReplaceItems(IEnumerable<AdminWorkflowItem> items)
    {
        Items.Clear();
        foreach (var item in items)
            Items.Add(item);
    }

    private void RefreshItems()
    {
        OnPropertyChanged(nameof(OrderedItems));
        OnPropertyChanged(nameof(ItemCount));
        OnPropertyChanged(nameof(ActionableCount));
        OnPropertyChanged(nameof(HasNoItems));
        OnPropertyChanged(nameof(SummaryText));
    }

    private void ShowDetails(object? parameter)
    {
        if (!CanShowDetails)
            return;
        if (parameter is not AdminWorkflowItem item)
            throw new ArgumentException("Tổ chức cần xem không hợp lệ.", nameof(parameter));

        SelectedItem = item;
        OnPropertyChanged(nameof(DetailMetrics));
        OnPropertyChanged(nameof(DetailDashboardTitle));
        OnPropertyChanged(nameof(DetailDashboardDescription));
        IsDetailsDialogOpen = true;
    }

    private void OpenAction(object? parameter)
    {
        if (parameter is not AdminWorkflowItem item)
            throw new ArgumentException("Mục cần xử lý không hợp lệ.", nameof(parameter));

        SelectedItem = item;
        SelectedAction = item.AvailableActions.FirstOrDefault() ?? string.Empty;
        ActionReason = string.Empty;
        ActionSupplement = string.Empty;
        ActionMessage = string.Empty;
        IsActionDialogOpen = true;
    }

    private void CloseActionDialog()
    {
        ActionReason = string.Empty;
        ActionSupplement = string.Empty;
        IsActionDialogOpen = false;
    }

    private async void ConfirmAction()
    {
        if (SelectedItem is null)
            throw new InvalidOperationException("Chưa chọn mục cần xử lý.");
        if (!SelectedItem.AvailableActions.Contains(SelectedAction, StringComparer.Ordinal))
        {
            ActionMessage = "Thao tác đã chọn không còn khả dụng.";
            return;
        }

        var reason = ActionReason.Trim();
        if (reason.Length == 0)
        {
            ActionMessage = "Vui lòng nhập lý do để ghi nhận thao tác quản trị.";
            return;
        }

        if (reason.Length > 500)
        {
            ActionMessage = "Lý do không được vượt quá 500 ký tự.";
            return;
        }

        var supplement = ActionSupplement.Trim();
        if (IsActionSupplementRequired && supplement.Length == 0)
        {
            ActionMessage = $"Vui lòng nhập {ActionSupplementLabel.ToLowerInvariant()}.";
            return;
        }

        if (supplement.Length > 120)
        {
            ActionMessage = "Thông tin bổ sung không được vượt quá 120 ký tự.";
            return;
        }

        var supplementError = ValidateActionSupplement(SelectedItem, SelectedAction, supplement);
        if (supplementError is not null)
        {
            ActionMessage = supplementError;
            return;
        }

        try
        {
            var updatedItem = await ApplyWorkflowActionAsync(SelectedItem, SelectedAction, reason, supplement);
            ReplaceItem(updatedItem);
            SelectedItem = updatedItem;
            await RefreshItemsAfterActionAsync();
            StatusMessage = $"Đã cập nhật: {updatedItem.Title}.";
            IsActionDialogOpen = false;
        }
        catch (Exception exception)
        {
            ActionMessage = $"Không thể cập nhật qua API: {exception.Message}";
        }
    }

    private void ReplaceItem(AdminWorkflowItem updatedItem)
    {
        var existingItem = Items.FirstOrDefault(item => item.Id == updatedItem.Id);
        if (existingItem is null)
            throw new InvalidOperationException($"Không tìm thấy mục {updatedItem.Id}.");

        Items[Items.IndexOf(existingItem)] = updatedItem;
    }

    private void OpenCreateDialog()
    {
        if (!CanCreateNew)
            throw new InvalidOperationException("Danh mục này không hỗ trợ tạo mới.");

        NewItemName = string.Empty;
        NewItemAmount = string.Empty;
        CreateReason = string.Empty;
        CreateMessage = string.Empty;
        IsCreateDialogOpen = true;
    }

    private void CloseCreateDialog()
    {
        NewItemName = string.Empty;
        CreateReason = string.Empty;
        IsCreateDialogOpen = false;
    }

    private async void CreateItem()
    {
        var name = NewItemName.Trim();
        if (name.Length == 0 || name.Length > 120)
        {
            CreateMessage = "Tên không được để trống và tối đa 120 ký tự.";
            return;
        }

        if (string.IsNullOrWhiteSpace(SelectedCreateOption))
        {
            CreateMessage = "Vui lòng chọn danh mục hoặc nguồn hóa đơn.";
            return;
        }

        var reason = CreateReason.Trim();
        if (reason.Length == 0 || reason.Length > 500)
        {
            CreateMessage = "Lý do bắt buộc và không được vượt quá 500 ký tự.";
            return;
        }

        decimal? amount = null;
        if (IsInvoiceCreation)
        {
            if (!decimal.TryParse(
                    NewItemAmount,
                    NumberStyles.Number,
                    CultureInfo.CurrentCulture,
                    out var parsedAmount) ||
                parsedAmount <= 0)
            {
                CreateMessage = "Số tiền phải là số dương hợp lệ.";
                return;
            }

            amount = parsedAmount;
        }

        if (!TryCreateWorkflowItem(name, SelectedCreateOption, amount, reason, out var item, out var error))
        {
            CreateMessage = error;
            return;
        }

        if (item is null)
            throw new InvalidOperationException("Không tạo được mục hợp lệ.");
        try
        {
            var createdItem = await PersistCreatedItemAsync(item, reason);
            if (createdItem is null)
                return;
            Items.Add(createdItem);
            StatusMessage = $"Đã thêm {createdItem.Title}.";
            CloseCreateDialog();
        }
        catch (Exception exception)
        {
            CreateMessage = $"Không thể tạo qua API: {exception.Message}";
        }
    }
}
