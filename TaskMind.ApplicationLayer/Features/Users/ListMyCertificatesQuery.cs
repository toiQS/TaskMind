using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Users.Dtos;

namespace TaskMind.ApplicationLayer.Features.Users;

/// <summary>Criteria for retrieving the signed-in user's certificates.</summary>
public sealed record ListMyCertificatesQuery(int Page = 1, int PageSize = 20)
    : IRequest<ServiceResult<PersonalCertificatesDto>>;
