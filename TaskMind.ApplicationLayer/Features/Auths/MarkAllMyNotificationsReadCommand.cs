using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Auths;

public sealed record MarkAllMyNotificationsReadCommand : IRequest<ServiceResult>;
