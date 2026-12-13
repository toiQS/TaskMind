using System.IO;
using System.Text;

namespace TaskMind.Apps.Utilities;

public static class ProjectFileCloneUtility
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static async Task<int> CloneLatestFilesAsync(
        IEnumerable<LocalStoredProjectFileVersion> versions,
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(versions);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        var root = Path.GetFullPath(destinationPath);
        Directory.CreateDirectory(root);
        var latestFiles = versions
            .Where(file => !file.IsHidden)
            .GroupBy(file => file.TargetPath, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.OrderByDescending(file => GetVersionNumber(file.Version))
                .ThenByDescending(file => file.UploadedAt)
                .First())
            .ToArray();

        foreach (var file in latestFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var targetPath = GetSafeTargetPath(root, file.TargetPath);
            var directory = Path.GetDirectoryName(targetPath)!;
            EnsureNoReparsePoint(root, directory);
            Directory.CreateDirectory(directory);
            EnsureNoReparsePoint(root, directory);

            var temporaryPath = targetPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var bytes = StrictUtf8.GetBytes(file.Content);
                await File.WriteAllBytesAsync(temporaryPath, bytes, cancellationToken);
                File.Move(temporaryPath, targetPath, overwrite: true);
            }
            catch
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
                throw;
            }
        }

        return latestFiles.Length;
    }

    private static string GetSafeTargetPath(string root, string relativePath)
    {
        var normalized = relativePath.Trim().Replace('\\', '/');
        if (normalized.Length == 0 ||
            Path.IsPathRooted(normalized) ||
            normalized.Contains(':') ||
            normalized.Split('/').Any(segment => segment is "" or "." or ".."))
            throw new InvalidDataException("Đường dẫn file phải là đường dẫn tương đối hợp lệ.");

        var target = Path.GetFullPath(Path.Combine(
            root,
            normalized.Replace('/', Path.DirectorySeparatorChar)));
        var rootPrefix = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!target.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Đường dẫn file nằm ngoài thư mục clone.");
        return target;
    }

    private static void EnsureNoReparsePoint(string root, string directory)
    {
        var rootFullPath = Path.GetFullPath(root);
        var current = directory;
        while (!string.Equals(current, rootFullPath, StringComparison.OrdinalIgnoreCase))
        {
            if (Directory.Exists(current) &&
                (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Không thể clone file thông qua thư mục liên kết tượng trưng.");

            current = Path.GetDirectoryName(current)
                      ?? throw new InvalidDataException("Đường dẫn clone không hợp lệ.");
        }
    }

    private static int GetVersionNumber(string version) =>
        int.TryParse(version.TrimStart('v', 'V'), out var number) ? number : 0;
}
