using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Net.Mail;
using System.Windows.Input;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Schools;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentProjectInvitation(
    string studentCode,
    string studentName,
    string email,
    DateTime sentAt) : ViewModelBase
{
    private string _status = "Pending";

    public string StudentCode { get; } = studentCode;
    public string StudentName { get; } = studentName;
    public string Email { get; } = email;
    public DateTime SentAt { get; } = sentAt;
    public string Status
    {
        get => _status;
        set
        {
            if (SetProperty(ref _status, value))
                OnPropertyChanged(nameof(StatusLabel));
        }
    }

    public string StatusLabel => Status switch
    {
        "Pending" => "Chờ xác nhận",
        "Accepted" => "Đã xác nhận",
        "Declined" => "Đã từ chối",
        _ => throw new InvalidOperationException($"Trạng thái lời mời không hợp lệ: {Status}.")
    };
}

