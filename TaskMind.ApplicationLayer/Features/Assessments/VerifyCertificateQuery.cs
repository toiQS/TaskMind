using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Requests public verification of a certificate by its verification code.</summary>
public sealed record VerifyCertificateQuery(string VerificationCode)
    : IRequest<ServiceResult<CertificateVerificationDto>>;
