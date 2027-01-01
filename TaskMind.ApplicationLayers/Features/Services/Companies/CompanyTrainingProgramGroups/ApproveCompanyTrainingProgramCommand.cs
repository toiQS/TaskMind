using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Companies;

public sealed record ApproveCompanyTrainingProgramCommand(Guid CompanyId, Guid ProgramId)
    : IRequest<ServiceResult<CompanyTrainingProgramResponse>>;
