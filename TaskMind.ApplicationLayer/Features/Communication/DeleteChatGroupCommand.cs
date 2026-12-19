using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Deletes a chat group identified by its group ID and records the moderation reason.</summary>
public sealed record DeleteChatGroupCommand(Guid GroupId, string Reason) : IRequest<ServiceResult>;
