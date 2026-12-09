using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows.Input;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolSubjectsViewModel : SchoolEditableManagementViewModel
{
    private static ObservableCollection<SchoolManagementRecord>? _subjectRecords;
    private SchoolSubjectTeacher? _selectedSubjectTeacher;
    private SchoolManagementRecord? _selectedTransferTarget;
    private string _transferReason = string.Empty;

    public SchoolSubjectsViewModel() : base(
        "Quản lý bộ môn",
        "Quản lý các bộ môn chuyên môn và chương trình liên quan.",
        GetSubjectRecords())
    {
        InitializeEditState();
        ImportExcelCommand = new RelayCommand(_ => ImportExcel());
        TransferTeacherCommand = new RelayCommand(_ => TransferTeacher(), CanTransferTeacher);
        SelectedSubjectTeacher = SelectedRecord?.SubjectTeachers.FirstOrDefault();
        RefreshTransferTargets();
    }

    public static ObservableCollection<SchoolManagementRecord> SubjectRecords => GetSubjectRecords();

    private static ObservableCollection<SchoolManagementRecord> GetSubjectRecords() =>
        _subjectRecords ??= new ObservableCollection<SchoolManagementRecord>(
        [
            new(Guid.NewGuid(), "Công nghệ thông tin", "6 lớp · 3 giảng viên minh họa",
                subjectTeachers:
                [
                    new(Guid.NewGuid(), "Lê Quốc Long", "Lập trình phần mềm"),
                    new(Guid.NewGuid(), "Phạm Ngọc Mai", "Khoa học dữ liệu"),
                    new(Guid.NewGuid(), "Trần Minh Quân", "Cơ sở dữ liệu")
                ]),
            new(Guid.NewGuid(), "Thiết kế sản phẩm", "4 lớp · 2 giảng viên minh họa",
                subjectTeachers:
                [
                    new(Guid.NewGuid(), "Nguyễn Thu Hà", "Thiết kế giao diện"),
                    new(Guid.NewGuid(), "Võ Thanh Tâm", "Trải nghiệm người dùng")
                ]),
            new(Guid.NewGuid(), "Kinh doanh", "3 lớp · 2 giảng viên minh họa",
                subjectTeachers:
                [
                    new(Guid.NewGuid(), "Đặng Gia Hân", "Marketing"),
                    new(Guid.NewGuid(), "Bùi Thanh Tùng", "Quản trị kinh doanh")
                ])
        ]);

    public RelayCommand ImportExcelCommand { get; }
    public RelayCommand TransferTeacherCommand { get; }
    public ObservableCollection<SchoolTeacherTransferAudit> TransferHistory { get; } = [];
    public ObservableCollection<SchoolManagementRecord> TransferTargets { get; } = [];
    public bool HasSelectedSubjectTeacher => SelectedSubjectTeacher is not null;
    public bool HasTransferHistory => TransferHistory.Count > 0;
    public bool HasTransferTargets => TransferTargets.Count > 0;

    public SchoolSubjectTeacher? SelectedSubjectTeacher
    {
        get => _selectedSubjectTeacher;
        set
        {
            if (SetProperty(ref _selectedSubjectTeacher, value))
            {
                OnPropertyChanged(nameof(HasSelectedSubjectTeacher));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public SchoolManagementRecord? SelectedTransferTarget
    {
        get => _selectedTransferTarget;
        set
        {
            if (SetProperty(ref _selectedTransferTarget, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    public string TransferReason
    {
        get => _transferReason;
        set
        {
            if (SetProperty(ref _transferReason, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    protected override void OnSelectedRecordChanged()
    {
        base.OnSelectedRecordChanged();
        SelectedSubjectTeacher = SelectedRecord?.SubjectTeachers.FirstOrDefault();
        RefreshTransferTargets();
    }

    private void RefreshTransferTargets()
    {
        TransferTargets.Clear();
        foreach (var subject in Records.Where(record => record != SelectedRecord))
            TransferTargets.Add(subject);

        SelectedTransferTarget = TransferTargets.FirstOrDefault();
        OnPropertyChanged(nameof(HasTransferTargets));
    }

    private bool CanTransferTeacher(object? _) =>
        SelectedRecord is not null &&
        SelectedSubjectTeacher is not null &&
        SelectedTransferTarget is not null &&
        SelectedTransferTarget != SelectedRecord;

    private void TransferTeacher()
    {
        if (!CanTransferTeacher(null) ||
            SelectedRecord is null ||
            SelectedSubjectTeacher is null ||
            SelectedTransferTarget is null)
        {
            StatusMessage = "Vui lòng chọn giảng viên, bộ môn đích và nhập lý do điều chuyển.";
            return;
        }

        var source = SelectedRecord;
        var target = SelectedTransferTarget;
        var teacher = SelectedSubjectTeacher;
        var reason = TransferReason.Trim();
        if (reason.Length == 0)
        {
            StatusMessage = "Lý do điều chuyển không được để trống.";
            return;
        }

        if (!source.SubjectTeachers.Remove(teacher))
            throw new InvalidOperationException("Giảng viên không còn thuộc bộ môn nguồn đã chọn.");

        target.SubjectTeachers.Add(teacher);
        TransferHistory.Insert(0, new SchoolTeacherTransferAudit(
            teacher.Name,
            source.Name,
            target.Name,
            reason,
            DateTime.Now.ToString("dd/MM/yyyy HH:mm")));
        SelectedSubjectTeacher = source.SubjectTeachers.FirstOrDefault();
        TransferReason = string.Empty;
        StatusMessage = $"Đã điều chuyển {teacher.Name} từ “{source.Name}” sang “{target.Name}” trong bản xem trước.";
        OnPropertyChanged(nameof(HasTransferHistory));
    }

    private void ImportExcel()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Chọn tệp Excel danh sách bộ môn",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var importedRows = SchoolExcelImportService.ReadSubjects(dialog.FileName);
            var knownNames = new HashSet<string>(
                Records.Select(record => record.Name),
                StringComparer.OrdinalIgnoreCase);
            var addedCount = 0;
            var duplicateCount = 0;

            foreach (var row in importedRows)
            {
                if (!knownNames.Add(row.Name))
                {
                    duplicateCount++;
                    continue;
                }

                Records.Add(CreateRecordModel(row.Name, row.Detail));
                addedCount++;
            }

            StatusMessage = addedCount == 0 && duplicateCount > 0
                ? $"Không có bộ môn mới để nhập; {duplicateCount} tên đã tồn tại."
                : addedCount == 0
                    ? "Không có bộ môn mới hợp lệ để nhập."
                : duplicateCount == 0
                    ? $"Đã nhập {addedCount} bộ môn từ tệp Excel vào bản xem trước."
                    : $"Đã nhập {addedCount} bộ môn; bỏ qua {duplicateCount} tên bị trùng.";
        }
        catch (InvalidDataException exception)
        {
            StatusMessage = $"Không thể nhập tệp Excel: {exception.Message}";
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or InvalidOperationException
                or OverflowException or System.Xml.XmlException)
        {
            StatusMessage = $"Không thể nhập tệp Excel: {exception.Message}";
        }
    }
}

