using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ExperienceGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Users;

/// <summary>Kinh nghiệm chỉ sinh từ hợp đồng lao động nên chỉ có thao tác đọc.</summary>
public sealed record ListPersonalExperiencesQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<ExperienceResult>>>;
