using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Deletes a chat group identified by its group ID.</summary>
public sealed record DeleteChatGroupCommand(Guid GroupId) : IRequest<ServiceResult>;
