using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentJobDetailsViewModel : ViewModelBase
{
    private readonly StudentJob _job;
    private string _statusMessage = string.Empty;

    public StudentJobDetailsViewModel(StudentJob job)
    {
        _job = job ?? throw new ArgumentNullException(nameof(job));
        ApplyCommand = new RelayCommand(_ => Apply(), _ => CanApply);
    }

    public StudentJob Job => _job;
    public bool CanApply => _job.IsEligible && !_job.IsApplied;
    public string ApplyLabel => _job.ApplyLabel;
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }
    public RelayCommand ApplyCommand { get; }

    private void Apply()
    {
        if (!CanApply)
            return;

        _job.IsApplied = true;
        StatusMessage = "Đã ghi nhận ứng tuyển trong bản xem trước.";
        OnPropertyChanged(nameof(CanApply));
        CommandManager.InvalidateRequerySuggested();
    }
}

