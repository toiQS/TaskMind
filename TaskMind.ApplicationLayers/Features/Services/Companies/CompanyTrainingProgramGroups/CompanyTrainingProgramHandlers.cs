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

public sealed partial class CompanyTrainingProgramHandlers(
    IApplicationDbContext db,
    ICurrentSessionProvider session) :
    IRequestHandler<ListCompanyTrainingProgramsQuery, ServiceResult<PageResult<CompanyTrainingProgramResponse>>>,
    IRequestHandler<GetCompanyTrainingProgramQuery, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<SubmitCompanyTrainingProgramCommand, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<ApproveCompanyTrainingProgramCommand, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<RejectCompanyTrainingProgramCommand, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<AssignCompanyTrainingProgramCommand, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<UpdateCompanyTrainingTaskCommand, ServiceResult<CompanyTrainingProgramResponse>>
{














    private async Task<Company?> LoadCompanyAsync(Guid companyId, CancellationToken ct) =>
        await db.Companies
            .Include(company => company.Members)
            .Include(company => company.Departments).ThenInclude(department => department.Members)
            .SingleOrDefaultAsync(company => company.Id == companyId, ct);

    private Task<CompanyTrainingProgram?> LoadProgramAsync(
        Guid companyId,
        Guid programId,
        CancellationToken ct) =>
        db.CompanyTrainingPrograms.Include(program => program.Tasks)
            .SingleOrDefaultAsync(program => program.Id == programId && program.CompanyId == companyId, ct);

    private async Task<CompanyTrainingProgramResponse[]> ToResponsesAsync(
        IReadOnlyCollection<CompanyTrainingProgram> programs,
        CancellationToken ct)
    {
        var userIds = programs.SelectMany(program => new[]
            {
                program.CreatedByUserId,
                program.ReviewedByUserId,
                program.AssignedStaffId
            })
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToArray();
        var users = await db.Users.AsNoTracking().Where(user => userIds.Contains(user.Id))
            .Select(user => new
            {
                user.Id,
                user.Profile.FirstName,
                user.Profile.LastName,
                user.Profile.NickName
            })
            .ToListAsync(ct);
        var names = users.ToDictionary(user => user.Id,
            user => DisplayName(user.LastName, user.FirstName, user.NickName));
        var projectIds = programs.SelectMany(program => program.Tasks)
            .Select(task => task.ProjectId).Distinct().ToArray();
        var projects = await db.CompanyProjects.AsNoTracking()
            .Where(project => projectIds.Contains(project.Id))
            .Select(project => new { project.Id, project.Project.Title })
            .ToListAsync(ct);
        var projectNames = projects.ToDictionary(project => project.Id, project => project.Title);

        return programs.Select(program => new CompanyTrainingProgramResponse(
            program.Id,
            program.CompanyId,
            program.Title,
            program.Topic,
            program.Requirements,
            program.Progress.ToString(),
            program.SequenceNumber,
            NameOf(names, program.CreatedByUserId),
            new DateTimeOffset(DateTime.SpecifyKind(program.CreateAt, DateTimeKind.Utc)),
            program.ReviewNote,
            program.ReviewedByUserId is { } reviewerId ? NameOf(names, reviewerId) : null,
            program.ReviewedAtUtc,
            program.AssignedStaffId,
            program.AssignedStaffId is { } staffId ? NameOf(names, staffId) : null,
            program.AssignedAtUtc,
            program.Tasks.Count(task => task.IsCompleted),
            program.Tasks.Count == 0 ? 0 : program.Tasks.Count(task => task.IsCompleted) * 100 / program.Tasks.Count,
            program.Progress == CompanyTrainingProgramStatus.Completed,
            program.Tasks.Select(task => new CompanyTrainingTaskResponse(
                task.Id,
                task.ProjectId,
                projectNames.GetValueOrDefault(task.ProjectId, task.ProjectId.ToString()),
                task.Requirement,
                task.IsCompleted,
                task.CompletedAtUtc)).ToArray()))
            .ToArray();
    }

    private static string NameOf(IReadOnlyDictionary<Guid, string> names, Guid id) =>
        names.GetValueOrDefault(id, id.ToString());

    private static string DisplayName(string lastName, string firstName, string nickName)
    {
        var name = $"{lastName} {firstName}".Trim();
        return name.Length > 0 ? name : nickName;
    }
}
