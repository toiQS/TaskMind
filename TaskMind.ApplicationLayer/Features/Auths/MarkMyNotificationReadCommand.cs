using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Auths;

public sealed record MarkMyNotificationReadCommand(Guid NotificationId) : IRequest<ServiceResult>;
