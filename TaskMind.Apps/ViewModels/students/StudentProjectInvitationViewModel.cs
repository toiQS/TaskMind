using TaskMind.Apps.Utilities;
using TaskMind.Apps.Models.Students;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentProjectInvitationViewModel : ViewModelBase
{
    private StudentProjectInvitation _model;

    public StudentProjectInvitationViewModel(StudentProjectInvitation model) =>
        _model = model ?? throw new ArgumentNullException(nameof(model));

    public StudentProjectInvitation Model
    {
        get => _model;
        private set => SetProperty(ref _model, value);
    }

    public string StudentCode => Model.StudentCode;
    public string StudentName => Model.StudentName;
    public string Email => Model.Email;
    public DateTime SentAt => Model.SentAt;
    public string Status => Model.Status;
    public string StatusLabel => Status switch
    {
        "Pending" => "Chờ xác nhận",
        "Accepted" => "Đã xác nhận",
        "Declined" => "Đã từ chối",
        _ => throw new InvalidOperationException($"Trạng thái lời mời không hợp lệ: {Status}.")
    };

    public void UpdateStatus(string status)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(status);
        if (status is not ("Pending" or "Accepted" or "Declined"))
            throw new ArgumentException($"Trạng thái lời mời không hợp lệ: {status}.", nameof(status));

        if (Status == status)
            return;

        Model = Model with { Status = status };
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(StatusLabel));
    }
}

