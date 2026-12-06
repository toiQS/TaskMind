using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyReportsViewModel : ViewModelBase
{
    private string _statusMessage = string.Empty;

    public CompanyReportsViewModel()
    {
        Rows =
        [
            new("Dự án", 12, 8, 2, 2),
            new("Nhân sự", 34, 30, 0, 4),
            new("Tuyển dụng", 5, 3, 0, 2),
            new("Phỏng vấn", 3, 1, 1, 1),
            new("Hợp đồng", 8, 3, 2, 1),
            new("Lịch hẹn", 4, 2, 1, 1)
        ];
        ExportCommand = new RelayCommand(_ => Export());
    }

    public ObservableCollection<CompanyReportRow> Rows { get; }
    public int CategoryCount => Rows.Count;
    public int TotalRecords => Rows.Sum(row => row.Total);
    public int NeedsAttentionCount => Rows.Sum(row => row.NeedsAttention);
    public string ReportPeriod => DateTime.Now.ToString("MM/yyyy");
    public string ReportPeriodLabel => $"Kỳ báo cáo: {ReportPeriod}";
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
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
    public RelayCommand ExportCommand { get; }

    private void Export()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Xuất báo cáo doanh nghiệp",
            Filter = "CSV UTF-8 (*.csv)|*.csv",
            FileName = $"BaoCaoDoanhNghiep_{DateTime.Now:yyyyMMdd}.csv",
            DefaultExt = ".csv",
            AddExtension = true
        };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            File.WriteAllText(dialog.FileName, BuildCsv(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            StatusMessage = $"Đã xuất báo cáo ra tệp: {dialog.FileName}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            StatusMessage = $"Không thể xuất báo cáo: {exception.Message}";
        }
    }

    private string BuildCsv()
    {
        var csv = new StringBuilder();
        csv.AppendLine("Danh mục,Tổng số,Đang xử lý,Hoàn thành,Cần chú ý");
        foreach (var row in Rows)
        {
            csv.Append(CsvField(row.Category)).Append(',')
                .Append(row.Total).Append(',')
                .Append(row.InProgress).Append(',')
                .Append(row.Completed).Append(',')
                .Append(row.NeedsAttention).AppendLine();
        }

        return csv.ToString();
    }

    private static string CsvField(string value) => $"\"{value.Replace("\"", "\"\"")}\"";
}

