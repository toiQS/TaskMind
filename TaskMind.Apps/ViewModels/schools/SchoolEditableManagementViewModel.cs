using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows.Input;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Schools;

public abstract class SchoolEditableManagementViewModel : SchoolManagementViewModel
{
    private string _editName = string.Empty;
    private string _editDetail = string.Empty;
    private bool _isEditing;

    protected SchoolEditableManagementViewModel(
        string title,
        string description,
        IEnumerable<SchoolManagementRecord> records) : base(title, description, records)
    {
        EditRecordCommand = new RelayCommand(_ => BeginEdit(), _ => SelectedRecord is not null && !IsEditing);
        SaveRecordCommand = new RelayCommand(_ => _ = SaveEditAsync(), _ => SelectedRecord is not null && IsEditing);
        CancelEditCommand = new RelayCommand(_ => CancelEdit(), _ => IsEditing);
    }

    public RelayCommand EditRecordCommand { get; }
    public RelayCommand SaveRecordCommand { get; }
    public RelayCommand CancelEditCommand { get; }

    public bool IsEditing
    {
        get => _isEditing;
        private set
        {
            if (SetProperty(ref _isEditing, value))
            {
                OnPropertyChanged(nameof(IsReadOnly));
                OnPropertyChanged(nameof(IsNotEditing));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public bool IsReadOnly => !IsEditing;
    public bool IsNotEditing => !IsEditing;

    public string EditName
    {
        get => _editName;
        set => SetProperty(ref _editName, value);
    }

    public string EditDetail
    {
        get => _editDetail;
        set => SetProperty(ref _editDetail, value);
    }

    protected void InitializeEditState() => LoadEditFields();

    protected override void OnSelectedRecordChanged()
    {
        IsEditing = false;
        LoadEditFields();
    }

    protected virtual void LoadAdditionalEditFields(SchoolManagementRecord? record)
    {
    }

    protected virtual void SaveAdditionalEditFields(SchoolManagementRecord record)
    {
    }

    protected virtual Task SaveAdditionalEditFieldsAsync(SchoolManagementRecord record) =>
        Task.CompletedTask;

    private void LoadEditFields()
    {
        EditName = SelectedRecord?.Name ?? string.Empty;
        EditDetail = SelectedRecord?.Detail ?? string.Empty;
        LoadAdditionalEditFields(SelectedRecord);
    }

    private void BeginEdit()
    {
        if (SelectedRecord is null)
            return;

        EditName = SelectedRecord.Name;
        EditDetail = SelectedRecord.Detail;
        LoadAdditionalEditFields(SelectedRecord);
        IsEditing = true;
        StatusMessage = string.Empty;
    }

    private async Task SaveEditAsync()
    {
        if (SelectedRecord is null)
            return;

        var name = EditName.Trim();
        if (name.Length == 0)
        {
            StatusMessage = "Tên không được để trống.";
            return;
        }

        SelectedRecord.Name = name;
        SelectedRecord.Detail = EditDetail.Trim();
        SaveAdditionalEditFields(SelectedRecord);
        await SaveAdditionalEditFieldsAsync(SelectedRecord);
        IsEditing = false;
        if (string.IsNullOrWhiteSpace(StatusMessage))
            StatusMessage = $"Đã lưu thay đổi “{name}”.";
    }

    private void CancelEdit()
    {
        if (SelectedRecord is not null)
        {
            EditName = SelectedRecord.Name;
            EditDetail = SelectedRecord.Detail;
            LoadAdditionalEditFields(SelectedRecord);
        }

        IsEditing = false;
        StatusMessage = "Đã hủy chỉnh sửa.";
    }
}

