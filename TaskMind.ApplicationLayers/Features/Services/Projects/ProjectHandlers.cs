using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Projects;

public sealed class ProjectHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<ListMyProjectsQuery, ServiceResult<IReadOnlyList<ProjectSummary>>>,
    IRequestHandler<GetPersonalProjectQuery, ServiceResult<ProjectSummary>>,
    IRequestHandler<GetCompanyProjectQuery, ServiceResult<ProjectSummary>>,
    IRequestHandler<CreatePersonalProjectCommand, ServiceResult<ProjectSummary>>,
    IRequestHandler<CreateCompanyProjectCommand, ServiceResult<ProjectSummary>>,
    IRequestHandler<UpdateCompanyProjectCommand, ServiceResult<ProjectSummary>>,
    IRequestHandler<ChangePersonalProjectStatusCommand, ServiceResult<ProjectSummary>>,
    IRequestHandler<ChangeCompanyProjectStatusCommand, ServiceResult<ProjectSummary>>
{
    public async Task<ServiceResult<IReadOnlyList<ProjectSummary>>> Handle(
        ListMyProjectsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<IReadOnlyList<ProjectSummary>>.Unauthorized();

        var personalProjects = await db.PersonalProjects.AsNoTracking()
            .Include(project => project.Project)
            .Where(project => project.Status == EntityStatus.Active &&
                project.Members.Any(member => member.UserId == userId &&
                member.JoinedAtUtc != null && member.LeftAtUtc == null))
            .ToListAsync(ct);
        var companyProjects = await db.CompanyProjects.AsNoTracking()
            .Include(project => project.Project)
            .Include(project => project.Members).ThenInclude(member => member.CompanyMember)
            .Where(project => project.Status == EntityStatus.Active &&
                project.Members.Any(member => member.LeftAt == null &&
                member.CompanyMember.UserId == userId && member.CompanyMember.Status == EntityStatus.Active) &&
                project.Company.Status == EntityStatus.Active)
            .ToListAsync(ct);

        var projects = personalProjects.Select(project => ProjectSummary.From(project))
            .Concat(companyProjects.Select(project => ProjectSummary.From(project)))
            .OrderByDescending(project => project.UpdatedAtUtc)
            .ToArray();
        return ServiceResult<IReadOnlyList<ProjectSummary>>.Success(projects);
    }

    public async Task<ServiceResult<ProjectSummary>> Handle(GetPersonalProjectQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<ProjectSummary>.Unauthorized();
        var project = await db.PersonalProjects.AsNoTracking()
            .Include(item => item.Project)
            .Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == query.ProjectId &&
                item.Status == EntityStatus.Active &&
                item.Members.Any(member => member.UserId == userId &&
                    member.JoinedAtUtc != null && member.LeftAtUtc == null), ct);
        return project is null
            ? ServiceResult<ProjectSummary>.NotFound("Không tìm thấy dự án cá nhân.")
            : ServiceResult<ProjectSummary>.Success(ProjectSummary.From(project));
    }

    public async Task<ServiceResult<ProjectSummary>> Handle(GetCompanyProjectQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<ProjectSummary>.Unauthorized();
        var project = await db.CompanyProjects.AsNoTracking()
            .Include(item => item.Project)
            .Include(item => item.Members).ThenInclude(member => member.CompanyMember)
            .SingleOrDefaultAsync(item => item.Id == query.CompanyProjectId &&
                item.Status == EntityStatus.Active &&
                item.CompanyId == query.CompanyId &&
                item.Company.Status == EntityStatus.Active &&
                item.Members.Any(member => member.LeftAt == null &&
                    member.CompanyMember.UserId == userId &&
                    member.CompanyMember.Status == EntityStatus.Active), ct);
        return project is null
            ? ServiceResult<ProjectSummary>.NotFound("Không tìm thấy dự án công ty.")
            : ServiceResult<ProjectSummary>.Success(ProjectSummary.From(project));
    }

    public async Task<ServiceResult<ProjectSummary>> Handle(CreatePersonalProjectCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<ProjectSummary>.Unauthorized();
        var owner = await db.Users.SingleOrDefaultAsync(user =>
            user.Id == userId && user.Status == EntityStatus.Active, ct);
        if (owner is null)
            return ServiceResult<ProjectSummary>.Forbidden("Tài khoản không hoạt động.");

        var created = PersonalProject.Create(owner, command.Title, command.Description);
        if (!created.IsSuccess || created.Data is null)
            return Convert<ProjectSummary, PersonalProject>(created);
        db.PersonalProjects.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProjectSummary>.Success(ProjectSummary.From(created.Data));
    }

    public async Task<ServiceResult<ProjectSummary>> Handle(CreateCompanyProjectCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<ProjectSummary>.Unauthorized();
        var company = await LoadCompany(command.CompanyId, ct);
        if (company is null)
            return ServiceResult<ProjectSummary>.NotFound("Không tìm thấy công ty.");

        var created = company.CreateProject(userId, userId, command.Title, command.Description);
        if (!created.IsSuccess || created.Data is null)
            return Convert<ProjectSummary, CompanyProject>(created);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProjectSummary>.Success(ProjectSummary.From(created.Data, userId));
    }

    public async Task<ServiceResult<ProjectSummary>> Handle(UpdateCompanyProjectCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<ProjectSummary>.Unauthorized();
        var company = await LoadCompanyForProject(command.CompanyId, command.CompanyProjectId, ct);
        if (company is null)
            return ServiceResult<ProjectSummary>.NotFound("Không tìm thấy dự án công ty.");

        var update = company.UpdateProject(userId, command.CompanyProjectId, command.Title, command.Description);
        if (!update.IsSuccess)
            return Convert<ProjectSummary>(update);
        await db.SaveChangesAsync(ct);
        var project = company.Projects.Single(item => item.Id == command.CompanyProjectId);
        return ServiceResult<ProjectSummary>.Success(ProjectSummary.From(project));
    }

    public async Task<ServiceResult<ProjectSummary>> Handle(ChangePersonalProjectStatusCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<ProjectSummary>.Unauthorized();
        var project = await db.PersonalProjects.Include(item => item.Project)
            .Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.ProjectId &&
                item.Status == EntityStatus.Active, ct);
        if (project is null)
            return ServiceResult<ProjectSummary>.NotFound("Không tìm thấy dự án cá nhân.");

        var change = project.ChangeStatus(userId, command.Status);
        if (!change.IsSuccess)
            return Convert<ProjectSummary>(change);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProjectSummary>.Success(ProjectSummary.From(project));
    }

    public async Task<ServiceResult<ProjectSummary>> Handle(ChangeCompanyProjectStatusCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<ProjectSummary>.Unauthorized();
        var company = await LoadCompanyForProject(command.CompanyId, command.CompanyProjectId, ct);
        if (company is null)
            return ServiceResult<ProjectSummary>.NotFound("Không tìm thấy dự án công ty.");

        var change = company.ChangeProjectStatus(userId, command.CompanyProjectId, command.Status);
        if (!change.IsSuccess)
            return Convert<ProjectSummary>(change);
        await db.SaveChangesAsync(ct);
        var project = company.Projects.Single(item => item.Id == command.CompanyProjectId);
        return ServiceResult<ProjectSummary>.Success(ProjectSummary.From(project));
    }

    private Task<Company?> LoadCompany(Guid id, CancellationToken ct) =>
        db.Companies
            .AsSplitQuery()
            .Include(company => company.Members)
            .Include(company => company.Departments).ThenInclude(department => department.Members)
            .Include(company => company.Projects).ThenInclude(project => project.Project)
            .Include(company => company.Projects).ThenInclude(project => project.Members)
            .Include(company => company.Chats).ThenInclude(chat => chat.Members)
            .SingleOrDefaultAsync(company => company.Id == id, ct);

    private Task<Company?> LoadCompanyForProject(Guid companyId, Guid projectId, CancellationToken ct) =>
        db.Companies
            .AsSplitQuery()
            .Include(company => company.Members)
            .Include(company => company.Departments).ThenInclude(department => department.Members)
            .Include(company => company.Chats).ThenInclude(chat => chat.Members)
            .Include(company => company.Projects).ThenInclude(project => project.Project)
            .Include(company => company.Projects).ThenInclude(project => project.Members)
                .ThenInclude(member => member.CompanyMember)
            .Include(company => company.Projects).ThenInclude(project => project.Acceptances)
            .SingleOrDefaultAsync(company => company.Id == companyId &&
                company.Projects.Any(project => project.Id == projectId), ct);

    private static ServiceResult<TOut> Convert<TOut>(ServiceResult result) =>
        result.IsSuccess ? ServiceResult<TOut>.Failure(result.Message) :
        result.IsNotFound ? ServiceResult<TOut>.NotFound(result.Message) :
        result.IsUnauthorized ? ServiceResult<TOut>.Unauthorized(result.Message) :
        result.IsForbidden ? ServiceResult<TOut>.Forbidden(result.Message) :
        result.IsConflict ? ServiceResult<TOut>.Conflict(result.Message) :
        result.IsError ? ServiceResult<TOut>.Error(result.Message) :
        ServiceResult<TOut>.Failure(result.Message);

    private static ServiceResult<TOut> Convert<TOut, TIn>(ServiceResult<TIn> result) =>
        result.IsSuccess ? ServiceResult<TOut>.Failure(result.Message) :
        result.IsNotFound ? ServiceResult<TOut>.NotFound(result.Message) :
        result.IsUnauthorized ? ServiceResult<TOut>.Unauthorized(result.Message) :
        result.IsForbidden ? ServiceResult<TOut>.Forbidden(result.Message) :
        result.IsConflict ? ServiceResult<TOut>.Conflict(result.Message) :
        result.IsError ? ServiceResult<TOut>.Error(result.Message) :
        ServiceResult<TOut>.Failure(result.Message);
}
