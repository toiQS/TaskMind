using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Request to mark the signed-in user's notifications as read.</summary>
public sealed record MarkAllMyNotificationsReadCommand : IRequest<ServiceResult>;
