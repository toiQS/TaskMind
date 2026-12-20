using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyReportsViewModel : ViewModelBase
{
    private string _statusMessage = string.Empty;
    private string _dataNotice = "Đang tải dữ liệu từ API...";
    private readonly Guid? _companyId = CompanyApiContext.CompanyId;

    public CompanyReportsViewModel()
    {
        Rows = [];
        ExportCommand = new RelayCommand(_ => Export());
        _ = LoadAsync();
    }

    public ObservableCollection<CompanyReportRow> Rows { get; }
    public int CategoryCount => Rows.Count;
    public int TotalRecords => Rows.Sum(row => row.Total);
    public int NeedsAttentionCount => Rows.Sum(row => row.NeedsAttention);
    public string ReportPeriod => DateTime.Now.ToString("MM/yyyy");
    public string ReportPeriodLabel => $"Kỳ báo cáo: {ReportPeriod}";
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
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

    private async Task LoadAsync()
    {
        if (_companyId is not { } companyId)
        {
            DataNotice = "Không tìm thấy mã công ty trong phiên đăng nhập.";
            return;
        }

        try
        {
            var from = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
            var to = DateOnly.FromDateTime(DateTime.Today);
            var report = await CompanyApiContext.PostRequiredAsync<ReportResponse>(
                $"companies/{companyId:D}/reports",
                new { From = from, To = to, Category = (string?)null });
            Rows.Clear();
            foreach (var group in report.Rows.GroupBy(row => row.Category))
                Rows.Add(new CompanyReportRow(group.Key, group.Count(), 0, 0, 0));
            OnPropertyChanged(nameof(CategoryCount));
            OnPropertyChanged(nameof(TotalRecords));
            OnPropertyChanged(nameof(NeedsAttentionCount));
            OnPropertyChanged(nameof(ReportPeriod));
            OnPropertyChanged(nameof(ReportPeriodLabel));
            DataNotice = "DỮ LIỆU TỪ API · API chỉ trả về dòng tài chính, không có trạng thái xử lý";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DataNotice = exception.Message;
        }
    }

    private sealed record ReportResponse(string Title, DateOnly From, DateOnly To, decimal? Total, IReadOnlyList<ReportRowResponse> Rows);
    private sealed record ReportRowResponse(string Label, string Category, decimal Amount, DateOnly Date);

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

