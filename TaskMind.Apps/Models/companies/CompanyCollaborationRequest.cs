using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyCollaborationRequest(
    string Id,
    CompanyCollaborationRequestType Type,
    string Title,
    string Organization,
    string ProjectName,
    string Description,
    string SubmittedAt,
    CompanyCollaborationRequestStatus Status)
{
    public string TypeLabel => Type switch
    {
        CompanyCollaborationRequestType.ProjectInvitation => "Lời mời tham gia dự án",
        CompanyCollaborationRequestType.ExternalRequest => "Yêu cầu từ bên ngoài",
        _ => throw new ArgumentOutOfRangeException(nameof(Type), Type, "Loại yêu cầu không được hỗ trợ.")
    };

    public string StatusLabel => Status switch
    {
        CompanyCollaborationRequestStatus.Pending => "Chờ xử lý",
        CompanyCollaborationRequestStatus.Accepted => "Đã chấp nhận",
        CompanyCollaborationRequestStatus.Rejected => "Đã từ chối",
        _ => throw new ArgumentOutOfRangeException(nameof(Status), Status, "Trạng thái yêu cầu không được hỗ trợ.")
    };
}

