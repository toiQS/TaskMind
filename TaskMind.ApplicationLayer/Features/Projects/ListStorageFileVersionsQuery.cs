using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a query for the version history of a repository file.</summary>
public sealed record ListStorageFileVersionsQuery(Guid ProjectId, string LocalFileId)
    : IRequest<ServiceResult<IReadOnlyCollection<StorageFileVersionDto>>>;
