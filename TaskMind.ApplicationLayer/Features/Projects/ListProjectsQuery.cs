using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ListProjectsQuery(
    string? Source,
    string? Status,
    string? Keyword,
    int Page,
    int PageSize) : IRequest<ServiceResult<ProjectPageDto>>;
