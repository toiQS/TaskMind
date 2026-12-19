namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>
///     Fields for nominating a student to a company for an internship or job opportunity.
/// <para>VI: Đề cử học viên tới công ty để nhận cơ hội thực tập hoặc việc làm.</para>
/// </summary>
public sealed record StudentNominationRequest(
    Guid StudentId,
    Guid? CompanyId,
    string Source,
    Guid? TeacherId,
    string TargetPosition,
    string Skills,
    string Achievement,
    bool StudentConsentConfirmed);

public sealed record ForwardStudentNominationRequest(Guid CompanyId);
