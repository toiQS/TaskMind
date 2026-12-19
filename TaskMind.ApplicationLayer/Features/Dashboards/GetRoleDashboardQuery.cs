using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Dashboards;

namespace TaskMind.ApplicationLayer.Features.Dashboards;

public sealed record GetRoleDashboardQuery(string Role)
    : IRequest<ServiceResult<DashboardResult>>;
