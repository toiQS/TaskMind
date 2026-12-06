using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TaskMind.Apps.Models.auths;

namespace TaskMind.Apps.Utilities;

public sealed class SessionStore
{
    private readonly string _filePath;

    // Gắn dữ liệu với riêng app; đổi v1 -> v2 khi thay đổi định dạng
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("TaskMind.Session.v1");

    public SessionStore(string appPath)
    {
        _filePath = Path.Combine(appPath, "session.dat");
    }

    public void Save(SavedSessionModel model)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(model);
        try
        {
            var encrypted = ProtectedData.Protect(json, Entropy, DataProtectionScope.CurrentUser);
            WriteAtomic(encrypted);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(json);
        }
    }

    public SavedSessionModel? Load()
    {
        try
        {
            if (!File.Exists(_filePath)) return null;

            var encrypted = File.ReadAllBytes(_filePath);
            var json = ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
            try
            {
                return JsonSerializer.Deserialize<SavedSessionModel>(json);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(json);
            }
        }
        catch (Exception ex) when (ex is JsonException or CryptographicException or IOException)
        {
            Clear(); // file hỏng, khác user Windows, khác máy...
            return null;
        }
    }

    public void Clear()
    {
        try
        {
            if (File.Exists(_filePath)) File.Delete(_filePath);
            if (File.Exists(_filePath + ".tmp")) File.Delete(_filePath + ".tmp");
        }
        catch (IOException) { /* log nếu cần */ }
    }

    private void WriteAtomic(byte[] content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        var tempPath = _filePath + ".tmp";
        File.WriteAllBytes(tempPath, content);

        if (File.Exists(_filePath))
            File.Replace(tempPath, _filePath, null);
        else
            File.Move(tempPath, _filePath);
    }
}