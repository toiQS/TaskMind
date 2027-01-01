using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

/// <summary>
/// Thỏa thuận dịch vụ song phương đơn giản; không thay thế hợp đồng có quy trình ký và hồ sơ riêng.
/// </summary>
public sealed class CompanyServiceAgreement : EntityBase
{
    public Guid ProposingCompanyId { get; private set; }
    public Guid PartnerCompanyId { get; private set; }
    public Guid ProposedByUserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Terms { get; private set; } = string.Empty;
    public decimal? Amount { get; private set; }
    public DateTime? StartsAtUtc { get; private set; }
    public DateTime? EndsAtUtc { get; private set; }
    public bool ProposerAccepted { get; private set; }
    public bool PartnerAccepted { get; private set; }
    public CompanyAgreementStatus Progress { get; private set; }
    public string? DecisionNote { get; private set; }

    private CompanyServiceAgreement() { }

    public static ServiceResult<CompanyServiceAgreement> Propose(
        Guid proposingCompanyId,
        Guid partnerCompanyId,
        Guid proposedByUserId,
        string title,
        string terms,
        decimal? amount,
        DateOnly? startsOn,
        DateOnly? endsOn)
    {
        if (proposingCompanyId == Guid.Empty || partnerCompanyId == Guid.Empty ||
            proposingCompanyId == partnerCompanyId || proposedByUserId == Guid.Empty)
            return ServiceResult<CompanyServiceAgreement>.Failure("Thông tin hai công ty không hợp lệ.");
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200 ||
            string.IsNullOrWhiteSpace(terms) || terms.Trim().Length > 5000)
            return ServiceResult<CompanyServiceAgreement>.Failure("Tiêu đề hoặc điều khoản hợp đồng không hợp lệ.");
        if (amount < 0 || startsOn is { } start && endsOn is { } end && end <= start)
            return ServiceResult<CompanyServiceAgreement>.Failure("Giá trị hoặc thời hạn hợp đồng không hợp lệ.");

        return ServiceResult<CompanyServiceAgreement>.Success(new CompanyServiceAgreement
        {
            ProposingCompanyId = proposingCompanyId,
            PartnerCompanyId = partnerCompanyId,
            ProposedByUserId = proposedByUserId,
            Title = title.Trim(),
            Terms = terms.Trim(),
            Amount = amount,
            StartsAtUtc = startsOn?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            EndsAtUtc = endsOn?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            ProposerAccepted = true,
            Progress = CompanyAgreementStatus.Pending
        });
    }

    public ServiceResult Decide(Guid actingCompanyId, string decision, string? note)
    {
        if (actingCompanyId != ProposingCompanyId && actingCompanyId != PartnerCompanyId)
            return ServiceResult.Forbidden("Công ty không phải là một bên của hợp đồng.");
        var normalized = decision?.Trim().ToLowerInvariant();

        if (Progress == CompanyAgreementStatus.Pending)
        {
            if (actingCompanyId != PartnerCompanyId)
                return ServiceResult.Forbidden("Chỉ công ty đối tác được phản hồi đề xuất.");
            if (normalized == "accept")
            {
                PartnerAccepted = true;
                Progress = CompanyAgreementStatus.Active;
                DecisionNote = null;
            }
            else if (normalized == "reject" && !string.IsNullOrWhiteSpace(note))
            {
                Progress = CompanyAgreementStatus.Rejected;
                DecisionNote = note.Trim();
            }
            else
            {
                return ServiceResult.Failure("Quyết định phải là accept hoặc reject kèm lý do.");
            }
        }
        else if (Progress == CompanyAgreementStatus.Active && normalized is "complete" or "dispute")
        {
            if (normalized == "dispute" && string.IsNullOrWhiteSpace(note))
                return ServiceResult.Failure("Phải nêu lý do tranh chấp.");
            Progress = normalized == "complete"
                ? CompanyAgreementStatus.Completed
                : CompanyAgreementStatus.Disputed;
            DecisionNote = normalized == "dispute" ? note?.Trim() : null;
        }
        else
        {
            return ServiceResult.Conflict("Hợp đồng không thể nhận quyết định này ở trạng thái hiện tại.");
        }

        MarkUpdated();
        return ServiceResult.Success($"Đã cập nhật trạng thái hợp đồng: {Progress}.");
    }
}
