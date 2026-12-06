using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Schools;

namespace TaskMind.Apps.ViewModels.Teachers;

public sealed class TeacherClassesViewModel : ViewModelBase
{
    private const string CurrentTeacherName = TeacherDashboardViewModel.PreviewTeacherName;
    private readonly ObservableCollection<SchoolManagementRecord> _schoolRecords;
    private readonly HashSet<SchoolManagementRecord> _observedSchoolRecords = [];
    private TeacherClass? _selectedClass;
    private bool _isDetailsOpen;
    private bool _isEditing;
    private string _newClassName = string.Empty;
    private string _newClassDetail = string.Empty;
    private string _editName = string.Empty;
    private string _editDetail = string.Empty;
    private string _editScheduleDays = string.Empty;
    private string _editScheduleTime = string.Empty;
    private string _editLocation = string.Empty;
    private string _statusMessage = string.Empty;
    private int _nextClassId = 4;

    public TeacherClassesViewModel()
    {
        Classes = [];
        Classes.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasClasses));
            OnPropertyChanged(nameof(HasNoClasses));
        };
        _schoolRecords = SchoolClassesViewModel.ScheduleRecords;
        _schoolRecords.CollectionChanged += (_, _) => RefreshSchoolClasses();
        RefreshSchoolClasses();

        CreateClassCommand = new RelayCommand(_ => CreateClass());
        OpenClassDetailsCommand = new RelayCommand(OpenClassDetails);
        CloseDetailsCommand = new RelayCommand(_ => IsDetailsOpen = false);
        BeginEditCommand = new RelayCommand(_ => BeginEdit(), _ => SelectedClass is not null && !IsEditing);
        SaveEditCommand = new RelayCommand(_ => SaveEdit(), _ => SelectedClass is not null && IsEditing);
        CancelEditCommand = new RelayCommand(_ => CancelEdit(), _ => IsEditing);
        ToggleStatusCommand = new RelayCommand(_ => ToggleStatus(), _ => SelectedClass is not null && !IsEditing);
        DeleteClassCommand = new RelayCommand(_ => DeleteClass(), _ => SelectedClass is not null && !IsEditing);
    }

    public ObservableCollection<TeacherClass> Classes { get; }
    public RelayCommand CreateClassCommand { get; }
    public RelayCommand OpenClassDetailsCommand { get; }
    public RelayCommand CloseDetailsCommand { get; }
    public RelayCommand BeginEditCommand { get; }
    public RelayCommand SaveEditCommand { get; }
    public RelayCommand CancelEditCommand { get; }
    public RelayCommand ToggleStatusCommand { get; }
    public RelayCommand DeleteClassCommand { get; }
    public string DataNotice => "LỚP, HỌC VIÊN, ĐÁNH GIÁ VÀ LỊCH ĐƯỢC ĐỒNG BỘ TỪ QUẢN TRỊ NHÀ TRƯỜNG · BẢN XEM TRƯỚC";
    public bool HasClasses => Classes.Count > 0;
    public bool HasNoClasses => !HasClasses;
    public bool HasSelectedClass => SelectedClass is not null;

    public TeacherClass? SelectedClass
    {
        get => _selectedClass;
        private set
        {
            if (!SetProperty(ref _selectedClass, value))
                return;
            OnPropertyChanged(nameof(HasSelectedClass));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool IsDetailsOpen
    {
        get => _isDetailsOpen;
        private set => SetProperty(ref _isDetailsOpen, value);
    }

    public bool IsEditing
    {
        get => _isEditing;
        private set
        {
            if (!SetProperty(ref _isEditing, value))
                return;
            OnPropertyChanged(nameof(IsNotEditing));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool IsNotEditing => !IsEditing;

    public string NewClassName
    {
        get => _newClassName;
        set => SetProperty(ref _newClassName, value);
    }

    public string NewClassDetail
    {
        get => _newClassDetail;
        set => SetProperty(ref _newClassDetail, value);
    }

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

    public string EditScheduleDays
    {
        get => _editScheduleDays;
        set => SetProperty(ref _editScheduleDays, value);
    }

    public string EditScheduleTime
    {
        get => _editScheduleTime;
        set => SetProperty(ref _editScheduleTime, value);
    }

    public string EditLocation
    {
        get => _editLocation;
        set => SetProperty(ref _editLocation, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    private void CreateClass()
    {
        var name = NewClassName.Trim();
        if (name.Length == 0)
        {
            StatusMessage = "Vui lòng nhập tên lớp.";
            return;
        }

        var newClass = new SchoolManagementRecord(
            $"CLASS-{_nextClassId++:000}",
            name,
            NewClassDetail.Trim(),
            teachers: [$"{CurrentTeacherName} · Giảng viên phụ trách"]);
        _schoolRecords.Insert(0, newClass);
        NewClassName = string.Empty;
        NewClassDetail = string.Empty;
        StatusMessage = $"Đã thêm lớp “{name}” vào bản xem trước.";
    }

    private void OpenClassDetails(object? parameter)
    {
        if (parameter is not TeacherClass teacherClass || !Classes.Contains(teacherClass))
            throw new ArgumentException("Lớp học cần xem chi tiết không hợp lệ.", nameof(parameter));

        SelectedClass = teacherClass;
        LoadEditFields();
        IsEditing = false;
        IsDetailsOpen = true;
        StatusMessage = string.Empty;
    }

    private void BeginEdit()
    {
        if (SelectedClass is null)
            return;
        LoadEditFields();
        IsEditing = true;
        StatusMessage = string.Empty;
    }

    private void SaveEdit()
    {
        if (SelectedClass is null)
            return;

        var name = EditName.Trim();
        if (name.Length == 0)
        {
            StatusMessage = "Tên lớp không được để trống.";
            return;
        }

        SelectedClass.Name = name;
        SelectedClass.Detail = EditDetail.Trim();
        SelectedClass.ScheduleDays = EditScheduleDays.Trim();
        SelectedClass.ScheduleTime = EditScheduleTime.Trim();
        SelectedClass.Location = EditLocation.Trim();
        IsEditing = false;
        StatusMessage = $"Đã lưu thay đổi lớp “{name}” trong bản xem trước.";
    }

    private void CancelEdit()
    {
        LoadEditFields();
        IsEditing = false;
        StatusMessage = "Đã hủy chỉnh sửa lớp.";
    }

    private void ToggleStatus()
    {
        if (SelectedClass is null)
            return;

        SelectedClass.IsActive = !SelectedClass.IsActive;
        StatusMessage = $"Đã cập nhật trạng thái lớp “{SelectedClass.Name}” trong bản xem trước.";
    }

    private void DeleteClass()
    {
        if (SelectedClass is null)
            return;

        var deleted = SelectedClass;
        if (deleted.SchoolRecord is not null)
            _schoolRecords.Remove(deleted.SchoolRecord);
        else
            Classes.Remove(deleted);
        if (ReferenceEquals(SelectedClass, deleted))
            SelectedClass = Classes.FirstOrDefault();
        IsDetailsOpen = false;
        OnPropertyChanged(nameof(HasClasses));
        OnPropertyChanged(nameof(HasNoClasses));
        StatusMessage = $"Đã xóa lớp “{deleted.Name}” khỏi bản xem trước.";
    }

    private void LoadEditFields()
    {
        EditName = SelectedClass?.Name ?? string.Empty;
        EditDetail = SelectedClass?.Detail ?? string.Empty;
        EditScheduleDays = SelectedClass?.ScheduleDays ?? string.Empty;
        EditScheduleTime = SelectedClass?.ScheduleTime ?? string.Empty;
        EditLocation = SelectedClass?.Location ?? string.Empty;
    }

    private void RefreshSchoolClasses()
    {
        foreach (var record in _observedSchoolRecords.Where(record => !_schoolRecords.Contains(record)).ToArray())
        {
            record.PropertyChanged -= OnSchoolRecordChanged;
            _observedSchoolRecords.Remove(record);
        }

        foreach (var record in _schoolRecords)
        {
            if (_observedSchoolRecords.Add(record))
                record.PropertyChanged += OnSchoolRecordChanged;
        }

        var assignedRecords = _schoolRecords
            .Where(record => record.Teachers.Any(teacher =>
                teacher.StartsWith(CurrentTeacherName, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        var assignedClasses = assignedRecords
            .Select(record => Classes.FirstOrDefault(teacherClass =>
                    ReferenceEquals(teacherClass.SchoolRecord, record))
                ?? new TeacherClass(record))
            .ToArray();
        var localClasses = Classes.Where(teacherClass => teacherClass.SchoolRecord is null).ToArray();

        Classes.Clear();
        foreach (var teacherClass in assignedClasses.Concat(localClasses))
            Classes.Add(teacherClass);

        if (SelectedClass is not null && !Classes.Contains(SelectedClass))
        {
            SelectedClass = null;
            IsDetailsOpen = false;
        }
    }

    private void OnSchoolRecordChanged(object? sender, PropertyChangedEventArgs e) =>
        RefreshSchoolClasses();
}

