using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Services.Notifications;

public sealed record ListMyNotificationsQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<NotificationResult>>>;
