namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Contains the metadata recorded after the file is stored by its configured provider.</summary>
public sealed record SaveStorageFileVersionRequest(
    string Path, string StorageObjectRef, string Version, string Description);
