using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Handles certificate verification requests.</summary>
public sealed class VerifyCertificateHandler :
    IRequestHandler<VerifyCertificateQuery, ServiceResult<CertificateVerificationDto>>
{
    private readonly IApplicationDbContext _dbContext;

    public VerifyCertificateHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>Looks up the certificate code and returns its verification details.</summary>
    public async Task<ServiceResult<CertificateVerificationDto>> Handle(
        VerifyCertificateQuery query,
        CancellationToken cancellationToken)
    {
        var code = query.VerificationCode?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code) || code.Length != 12 ||
            code.Any(character => !char.IsAsciiLetterOrDigit(character)))
            return ServiceResult<CertificateVerificationDto>.Failure("Mã xác minh phải gồm 12 ký tự chữ hoặc số.");

        var certificate = await _dbContext.Certificates.AsNoTracking()
            .SingleOrDefaultAsync(item => item.VerificationCode == code, cancellationToken);
        if (certificate is null)
            return ServiceResult<CertificateVerificationDto>.NotFound("Không tìm thấy chứng chỉ hợp lệ.");

        var user = await _dbContext.Users.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == certificate.UserId,
                cancellationToken);
        if (user is null)
            return ServiceResult<CertificateVerificationDto>.NotFound("Không tìm thấy chứng chỉ hợp lệ.");

        string? title = null;
        if (certificate.SubmissionId.HasValue)
        {
            title = await (
                    from submission in _dbContext.Submissions.AsNoTracking()
                    join paper in _dbContext.TestPapers.AsNoTracking()
                        on submission.TestPaperId equals paper.Id
                    where submission.Id == certificate.SubmissionId.Value
                    select paper.Title)
                .SingleOrDefaultAsync(cancellationToken);
        }

        return ServiceResult<CertificateVerificationDto>.Success(new CertificateVerificationDto
        {
            IsValid = true,
            VerificationCode = certificate.VerificationCode,
            RecipientName = string.Join(' ', new[] { user.Profile.FirstName, user.Profile.LastName }
                .Where(name => !string.IsNullOrWhiteSpace(name))),
            TestPaperTitle = title,
            IssuedAtUtc = certificate.IssuedAtUtc
        });
    }
}
