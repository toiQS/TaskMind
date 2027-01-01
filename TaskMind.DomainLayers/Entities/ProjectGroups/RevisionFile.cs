using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

    public sealed record RevisionFile(string Path, string StorageObjectRef, string ContentHash, long Size)
    {
        public bool IsValid =>
            !string.IsNullOrWhiteSpace(Path) && !Path.StartsWith('/') && !Path.Contains(':') && !Path.Contains('\\') &&
            !Path.Split('/').Any(s => s is "" or "." or "..") &&
            !string.IsNullOrWhiteSpace(StorageObjectRef) && Size >= 0 &&
            ContentHash is { Length: 64 } && ContentHash.All(Uri.IsHexDigit);
    }
