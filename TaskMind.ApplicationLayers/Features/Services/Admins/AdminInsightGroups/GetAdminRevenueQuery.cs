using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Admins;

public sealed record GetAdminRevenueQuery(DateOnly From, DateOnly To) : IRequest<ServiceResult<ReportResult>>;
