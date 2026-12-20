using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentJobDetailsViewModel : ViewModelBase
{
    private readonly StudentJob _job;
    private string _statusMessage = string.Empty;
    private string _resumeReference = string.Empty;
    private string _coverLetter = string.Empty;

    public StudentJobDetailsViewModel(StudentJob job)
    {
        _job = job ?? throw new ArgumentNullException(nameof(job));
        ApplyCommand = new RelayCommand(_ => _ = ApplyAsync(), _ => CanApply);
    }

    public StudentJob Job => _job;
    public bool CanApply => _job.IsEligible && !_job.IsApplied;
    public string ApplyLabel => _job.ApplyLabel;
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }
    public string ResumeReference
    {
        get => _resumeReference;
        set => SetProperty(ref _resumeReference, value);
    }
    public string CoverLetter
    {
        get => _coverLetter;
        set => SetProperty(ref _coverLetter, value);
    }
    public RelayCommand ApplyCommand { get; }

    private async Task ApplyAsync()
    {
        if (!CanApply)
            return;

        if (_job.Id is not { } jobId)
        {
            StatusMessage = "Tin tuyển dụng chưa có mã API.";
            return;
        }
        if (string.IsNullOrWhiteSpace(ResumeReference))
        {
            StatusMessage = "API yêu cầu ResumeReference; màn hình chưa cung cấp trường chọn hồ sơ.";
            return;
        }

        try
        {
            var response = await ApiServices.Shared.PostAsync<JobApplicationResponse>(
                $"job-postings/{jobId:D}/applications",
                new { resumeReference = ResumeReference.Trim(), coverLetter = CoverLetter });
            if (!response.Succeeded)
            {
                StatusMessage = response.Message;
                return;
            }

            _job.IsApplied = true;
            StatusMessage = response.Message;
        }
        catch (HttpRequestException exception)
        {
            StatusMessage = exception.Message;
        }
        catch (TaskCanceledException)
        {
            StatusMessage = "Yêu cầu ứng tuyển đã hết thời gian chờ.";
        }
        OnPropertyChanged(nameof(CanApply));
        CommandManager.InvalidateRequerySuggested();
    }

    public sealed record JobApplicationResponse(
        Guid Id, Guid JobId, string ApplicantName, string Status, DateTimeOffset AppliedAt);
}

