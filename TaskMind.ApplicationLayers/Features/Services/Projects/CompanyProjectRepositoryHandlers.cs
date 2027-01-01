using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;

namespace TaskMind.ApplicationLayers.Features.Services.Projects;

public sealed class CompanyProjectRepositoryHandlers(
    IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<GetCompanyProjectRepositoryQuery, ServiceResult<ProjectRepositoryInfo>>,
    IRequestHandler<CreateCompanyProjectRepositoryCommand, ServiceResult<ProjectRepositoryInfo>>,
    IRequestHandler<CommitCompanyProjectRevisionCommand, ServiceResult<ProjectRevisionInfo>>,
    IRequestHandler<ReviewCompanyProjectRevisionCommand, ServiceResult<ProjectRevisionInfo>>,
    IRequestHandler<PromoteCompanyProjectRevisionCommand, ServiceResult<ProjectRepositoryInfo>>,
    IRequestHandler<RollbackCompanyProjectRevisionCommand, ServiceResult<ProjectRepositoryInfo>>,
    IRequestHandler<RedactCompanyProjectRevisionCommand, ServiceResult<ProjectRevisionInfo>>,
    IRequestHandler<RegisterCompanyProjectWorkspaceCommand, ServiceResult<ProjectWorkspaceInfo>>,
    IRequestHandler<SyncCompanyProjectWorkspaceCommand, ServiceResult<ProjectWorkspaceInfo>>,
    IRequestHandler<RevokeCompanyProjectWorkspaceCommand, ServiceResult<ProjectWorkspaceInfo>>
{
    public async Task<ServiceResult<ProjectRepositoryInfo>> Handle(
        GetCompanyProjectRepositoryQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectRepositoryInfo>.Unauthorized();
        var company = await Load(query.CompanyId, query.CompanyProjectId, ct);
        var project = ProjectWorkflowSupport.FindCompanyProject(company, query.CompanyProjectId);
        if (company is null || project is null)
            return ServiceResult<ProjectRepositoryInfo>.NotFound("Không tìm thấy dự án công ty.");
        if (!ProjectWorkflowSupport.CanReadCompanyProject(company, project, userId))
            return ServiceResult<ProjectRepositoryInfo>.Forbidden();
        if (project.Repository is null)
            return ServiceResult<ProjectRepositoryInfo>.NotFound("Dự án chưa có kho mã.");

        var revisions = await LoadRevisions(project.Repository.Id, ct);
        return ServiceResult<ProjectRepositoryInfo>.Success(
            ProjectWorkflowSupport.MapRepository(project.Repository, revisions.Select(ProjectWorkflowSupport.MapRevision).ToArray()));
    }

    public async Task<ServiceResult<ProjectRepositoryInfo>> Handle(
        CreateCompanyProjectRepositoryCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectRepositoryInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        if (company is null) return ServiceResult<ProjectRepositoryInfo>.NotFound("Không tìm thấy dự án công ty.");
        var result = company.CreateRepository(
            userId, command.CompanyProjectId, command.StorageProvider, command.StorageRootRef);
        if (!result.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectRepositoryInfo>(result);
        await db.SaveChangesAsync(ct);
        var repository = ProjectWorkflowSupport.FindCompanyProject(company, command.CompanyProjectId)!.Repository!;
        return ServiceResult<ProjectRepositoryInfo>.Success(ProjectWorkflowSupport.MapRepository(repository));
    }

    public async Task<ServiceResult<ProjectRevisionInfo>> Handle(
        CommitCompanyProjectRevisionCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectRevisionInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        if (company is null) return ServiceResult<ProjectRevisionInfo>.NotFound("Không tìm thấy dự án công ty.");
        var created = company.Commit(userId, command.CompanyProjectId, command.ExpectedParentId,
            command.Message, command.Files);
        if (!created.IsSuccess || created.Data is null)
            return ProjectWorkflowSupport.ToResult<ProjectRevisionInfo, ProjectRevision>(created);
        db.ProjectRevisions.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProjectRevisionInfo>.Success(
            ProjectWorkflowSupport.MapRevision(created.Data, userId));
    }

    public async Task<ServiceResult<ProjectRevisionInfo>> Handle(
        ReviewCompanyProjectRevisionCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectRevisionInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        var project = ProjectWorkflowSupport.FindCompanyProject(company, command.CompanyProjectId);
        if (company is null || project is null)
            return ServiceResult<ProjectRevisionInfo>.NotFound("Không tìm thấy dự án công ty.");
        if (project.Repository is null)
            return ServiceResult<ProjectRevisionInfo>.NotFound("Dự án chưa có kho mã.");
        var revision = await LoadRevision(project.Repository.Id, command.RevisionId, ct);
        if (revision is null) return ServiceResult<ProjectRevisionInfo>.NotFound("Không tìm thấy commit.");
        var reviewed = company.ReviewRevision(userId, command.CompanyProjectId, revision,
            command.Target, command.Result, command.Comment);
        if (!reviewed.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectRevisionInfo>(reviewed);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProjectRevisionInfo>.Success(ProjectWorkflowSupport.MapRevision(revision));
    }

    public async Task<ServiceResult<ProjectRepositoryInfo>> Handle(
        PromoteCompanyProjectRevisionCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectRepositoryInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        var project = ProjectWorkflowSupport.FindCompanyProject(company, command.CompanyProjectId);
        if (company is null || project is null)
            return ServiceResult<ProjectRepositoryInfo>.NotFound("Không tìm thấy dự án công ty.");
        if (project.Repository is null)
            return ServiceResult<ProjectRepositoryInfo>.NotFound("Dự án chưa có kho mã.");
        var revision = await LoadRevision(project.Repository.Id, command.RevisionId, ct);
        if (revision is null) return ServiceResult<ProjectRepositoryInfo>.NotFound("Không tìm thấy commit.");
        var promoted = company.Promote(userId, command.CompanyProjectId, revision, command.Target);
        if (!promoted.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectRepositoryInfo>(promoted);
        await db.SaveChangesAsync(ct);
        var revisions = await LoadRevisions(project.Repository.Id, ct);
        return ServiceResult<ProjectRepositoryInfo>.Success(
            ProjectWorkflowSupport.MapRepository(project.Repository, revisions.Select(ProjectWorkflowSupport.MapRevision).ToArray()));
    }

    public async Task<ServiceResult<ProjectRepositoryInfo>> Handle(
        RollbackCompanyProjectRevisionCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectRepositoryInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        var project = ProjectWorkflowSupport.FindCompanyProject(company, command.CompanyProjectId);
        if (company is null || project is null)
            return ServiceResult<ProjectRepositoryInfo>.NotFound("Không tìm thấy dự án công ty.");
        if (project.Repository is null)
            return ServiceResult<ProjectRepositoryInfo>.NotFound("Dự án chưa có kho mã.");
        var revision = await LoadRevision(project.Repository.Id, command.RevisionId, ct);
        if (revision is null) return ServiceResult<ProjectRepositoryInfo>.NotFound("Không tìm thấy commit.");
        var rolledBack = company.Rollback(userId, command.CompanyProjectId, revision);
        if (!rolledBack.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectRepositoryInfo>(rolledBack);
        await db.SaveChangesAsync(ct);
        var revisions = await LoadRevisions(project.Repository.Id, ct);
        return ServiceResult<ProjectRepositoryInfo>.Success(
            ProjectWorkflowSupport.MapRepository(project.Repository, revisions.Select(ProjectWorkflowSupport.MapRevision).ToArray()));
    }

    public async Task<ServiceResult<ProjectRevisionInfo>> Handle(
        RedactCompanyProjectRevisionCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectRevisionInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        var project = ProjectWorkflowSupport.FindCompanyProject(company, command.CompanyProjectId);
        if (company is null || project is null)
            return ServiceResult<ProjectRevisionInfo>.NotFound("Không tìm thấy dự án công ty.");
        if (project.Repository is null)
            return ServiceResult<ProjectRevisionInfo>.NotFound("Dự án chưa có kho mã.");
        var revision = await LoadRevision(project.Repository.Id, command.RevisionId, ct);
        if (revision is null) return ServiceResult<ProjectRevisionInfo>.NotFound("Không tìm thấy commit.");
        var redacted = company.RedactRevision(userId, command.CompanyProjectId, revision);
        if (!redacted.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectRevisionInfo>(redacted);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProjectRevisionInfo>.Success(ProjectWorkflowSupport.MapRevision(revision));
    }

    public async Task<ServiceResult<ProjectWorkspaceInfo>> Handle(
        RegisterCompanyProjectWorkspaceCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectWorkspaceInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        if (company is null) return ServiceResult<ProjectWorkspaceInfo>.NotFound("Không tìm thấy dự án công ty.");
        var registered = company.RegisterWorkspace(userId, command.CompanyProjectId, command.DeviceName);
        if (!registered.IsSuccess || registered.Data is null)
            return ProjectWorkflowSupport.ToResult<ProjectWorkspaceInfo, LocalProjectWorkspace>(registered);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProjectWorkspaceInfo>.Success(ProjectWorkflowSupport.MapWorkspace(registered.Data));
    }

    public async Task<ServiceResult<ProjectWorkspaceInfo>> Handle(
        SyncCompanyProjectWorkspaceCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectWorkspaceInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        var project = ProjectWorkflowSupport.FindCompanyProject(company, command.CompanyProjectId);
        if (company is null || project is null)
            return ServiceResult<ProjectWorkspaceInfo>.NotFound("Không tìm thấy dự án công ty.");
        if (project.Repository is null)
            return ServiceResult<ProjectWorkspaceInfo>.NotFound("Dự án chưa có kho mã.");
        var workspace = project.Repository.Workspaces.SingleOrDefault(item => item.Id == command.WorkspaceId);
        if (workspace is null) return ServiceResult<ProjectWorkspaceInfo>.NotFound("Không tìm thấy workspace.");
        var revision = await LoadRevision(project.Repository.Id, command.RevisionId, ct);
        if (revision is null) return ServiceResult<ProjectWorkspaceInfo>.NotFound("Không tìm thấy commit.");
        var synced = company.SyncWorkspace(userId, command.CompanyProjectId, command.WorkspaceId, revision);
        if (!synced.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectWorkspaceInfo>(synced);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProjectWorkspaceInfo>.Success(ProjectWorkflowSupport.MapWorkspace(workspace));
    }

    public async Task<ServiceResult<ProjectWorkspaceInfo>> Handle(
        RevokeCompanyProjectWorkspaceCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectWorkspaceInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        var project = ProjectWorkflowSupport.FindCompanyProject(company, command.CompanyProjectId);
        if (company is null || project is null)
            return ServiceResult<ProjectWorkspaceInfo>.NotFound("Không tìm thấy dự án công ty.");
        if (project.Repository is null)
            return ServiceResult<ProjectWorkspaceInfo>.NotFound("Dự án chưa có kho mã.");
        var workspace = project.Repository.Workspaces.SingleOrDefault(item => item.Id == command.WorkspaceId);
        if (workspace is null) return ServiceResult<ProjectWorkspaceInfo>.NotFound("Không tìm thấy workspace.");
        var revoked = company.RevokeWorkspace(userId, command.CompanyProjectId, command.WorkspaceId);
        if (!revoked.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectWorkspaceInfo>(revoked);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProjectWorkspaceInfo>.Success(ProjectWorkflowSupport.MapWorkspace(workspace));
    }

    private Task<Company?> Load(Guid companyId, Guid companyProjectId, CancellationToken ct) =>
        ProjectWorkflowSupport.LoadCompany(db, companyId, companyProjectId, ct);

    private Task<List<ProjectRevision>> LoadRevisions(Guid repositoryId, CancellationToken ct) =>
        db.ProjectRevisions.AsNoTracking()
            .Include(revision => revision.Reviews)
            .Include(revision => revision.AuthorMember).ThenInclude(member => member.CompanyMember)
            .Include(revision => revision.Files)
            .Where(revision => revision.RepositoryId == repositoryId)
            .OrderBy(revision => revision.CommittedAtUtc)
            .ToListAsync(ct);

    private Task<ProjectRevision?> LoadRevision(Guid repositoryId, Guid revisionId, CancellationToken ct) =>
        db.ProjectRevisions
            .Include(revision => revision.Reviews)
            .Include(revision => revision.AuthorMember).ThenInclude(member => member.CompanyMember)
            .Include(revision => revision.Files)
            .SingleOrDefaultAsync(revision => revision.Id == revisionId && revision.RepositoryId == repositoryId, ct);
}
