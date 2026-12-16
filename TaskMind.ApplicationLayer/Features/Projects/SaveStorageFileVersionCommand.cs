using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents saving a new version of a file in a project repository.</summary>
public sealed record SaveStorageFileVersionCommand(
    Guid ProjectId, string Environment, SaveStorageFileVersionRequest Request)
    : IRequest<ServiceResult<StorageFileVersionDto>>;
