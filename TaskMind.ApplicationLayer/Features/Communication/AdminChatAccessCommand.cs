using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record AdminChatAccessCommand(
    Guid GroupId, string Reason, DateTimeOffset? Before, int PageSize)
    : IRequest<ServiceResult<AdminChatAccessDto>>;
