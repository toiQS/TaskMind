using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Services.Notifications;

public sealed record MarkMyNotificationReadCommand(Guid NotificationId) : IRequest<ServiceResult>;
