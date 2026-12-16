using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Criteria for retrieving the signed-in user's certificates.</summary>
public sealed record ListMyCertificatesQuery(int Page = 1, int PageSize = 20)
    : IRequest<ServiceResult<PersonalCertificatesDto>>;
