using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows.Input;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Schools;

public abstract class SchoolManagementViewModel : ViewModelBase
{
    private SchoolManagementRecord? _selectedRecord;
    private string _newRecordName = string.Empty;
    private string _newRecordDetail = string.Empty;
    private string _statusMessage = string.Empty;
    private int _nextId;

    protected SchoolManagementViewModel(
        string title,
        string description,
        IEnumerable<SchoolManagementRecord> records)
    {
        Title = title;
        Description = description;
        Records = records as ObservableCollection<SchoolManagementRecord>
            ?? new ObservableCollection<SchoolManagementRecord>(records);
        _nextId = Records.Count + 1;
        _selectedRecord = Records.FirstOrDefault();
        CreateRecordCommand = new RelayCommand(_ => _ = CreateRecordAsync());
        ToggleStatusCommand = new RelayCommand(_ => ToggleStatus(), _ => SelectedRecord is not null);
        DeleteRecordCommand = new RelayCommand(_ => DeleteRecord(), _ => SelectedRecord is not null);
    }

    public string Title { get; }
    public string Description { get; }
    private string _dataNotice = "Đang tải dữ liệu quản trị trường từ API...";
    public string DataNotice
    {
        get => _dataNotice;
        protected set => SetProperty(ref _dataNotice, value);
    }
    public ObservableCollection<SchoolManagementRecord> Records { get; }
    public RelayCommand CreateRecordCommand { get; }
    public RelayCommand ToggleStatusCommand { get; }
    public RelayCommand DeleteRecordCommand { get; }
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public SchoolManagementRecord? SelectedRecord
    {
        get => _selectedRecord;
        set
        {
            if (SetProperty(ref _selectedRecord, value))
            {
                OnSelectedRecordChanged();
                CommandManager.InvalidateRequerySuggested();
                OnPropertyChanged(nameof(HasSelectedRecord));
            }
        }
    }

    public bool HasSelectedRecord => SelectedRecord is not null;

    public string NewRecordName
    {
        get => _newRecordName;
        set => SetProperty(ref _newRecordName, value);
    }

    public string NewRecordDetail
    {
        get => _newRecordDetail;
        set => SetProperty(ref _newRecordDetail, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        protected set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    protected virtual void OnSelectedRecordChanged()
    {
    }

    private async Task CreateRecordAsync()
    {
        var name = NewRecordName.Trim();
        if (name.Length == 0)
        {
            StatusMessage = "Vui lòng nhập tên trước khi tạo danh mục.";
            return;
        }

        if (await CreateRecordViaApiAsync(name, NewRecordDetail.Trim()))
        {
            NewRecordName = string.Empty;
            NewRecordDetail = string.Empty;
            return;
        }

        var record = CreateRecordModel(name, NewRecordDetail.Trim());
        Records.Insert(0, record);
        SelectedRecord = record;
        NewRecordName = string.Empty;
        NewRecordDetail = string.Empty;
        StatusMessage = $"Đã thêm “{name}” vào bản xem trước.";
    }

    protected SchoolManagementRecord CreateRecordModel(string name, string detail) =>
        new(Guid.NewGuid(), name, detail);

    protected virtual Task<bool> CreateRecordViaApiAsync(string name, string detail) =>
        Task.FromResult(false);

    private void ToggleStatus()
    {
        if (SelectedRecord is null)
            return;

        SelectedRecord.IsActive = !SelectedRecord.IsActive;
        StatusMessage = $"Đã cập nhật trạng thái “{SelectedRecord.Name}” trong bản xem trước.";
    }

    private void DeleteRecord()
    {
        if (SelectedRecord is null)
            return;

        var deletedRecord = SelectedRecord;
        var index = Records.IndexOf(deletedRecord);
        Records.Remove(deletedRecord);
        SelectedRecord = Records.Count == 0 ? null : Records[Math.Min(index, Records.Count - 1)];
        StatusMessage = $"Đã xóa “{deletedRecord.Name}” khỏi bản xem trước.";
    }
}

