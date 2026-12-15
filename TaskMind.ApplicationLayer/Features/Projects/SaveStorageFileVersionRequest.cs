namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Contains the storage-provider metadata for a new file version.</summary>
public sealed record SaveStorageFileVersionRequest(string FileId, string Path, string Version);
