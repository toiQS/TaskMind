using System.Net;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Features.Services.Auths;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Admins;

public sealed record ListAdminAccountsQuery(string? Role, string? Status, string? Search, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<AdminAccountResult>>>;
