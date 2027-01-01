using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Features.Services.Auths;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Admins;

public sealed record GetRestrictedAccountAccessAppealQuery(
    Guid AppealId, AccountAccessAppealCredentialRequest Credentials)
    : IRequest<ServiceResult<AccountAccessAppealResponse>>;
