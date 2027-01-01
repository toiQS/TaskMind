using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Skills;

public sealed partial class SkillLevelUpRequestHandler(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<CreateSkillLevelUpRequestCommand, ServiceResult<Guid>>,
    IRequestHandler<LinkSkillAssessmentSubmissionCommand, ServiceResult>,
    IRequestHandler<ListMySkillLevelUpRequestsQuery, ServiceResult<PageResult<SkillLevelRequestSummary>>>,
    IRequestHandler<DecideSkillLevelUpRequestCommand, ServiceResult>
{







}
