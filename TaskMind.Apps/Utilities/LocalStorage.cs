using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TaskMind.Apps.Utilities
{
    public class LocalStorage<T> where T : class
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("akai");

        public string _filePath { get; private set; }
        public string _fileName { get; private set; }

        public LocalStorage(string fileName, string? filePath = null)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                var localStorage = AppContext.BaseDirectory;
                var slipstreamPath = localStorage.Split("\\");
                int index = slipstreamPath.IndexOf("TaskMind");

                // Không tìm thấy "TaskMind" -> dùng thư mục chạy app, tránh đường dẫn rỗng
                string newPath = index >= 0
                    ? string.Join("\\", slipstreamPath.Take(index + 1))
                    : localStorage;

                _filePath = Path.Combine(newPath, "AppData");
            }
            else
            {
                _filePath = filePath;
            }

            _fileName = fileName;
            Directory.CreateDirectory(_filePath);
        }

        private string FullPath(string? name = null) =>
            Path.Combine(_filePath, $"{name ?? _fileName}.dat");

        private byte[]? ReadDecrypted(string? fileName)
        {
            try
            {
                var encrypted = File.ReadAllBytes(FullPath(fileName));
                return ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
        }

        public byte[] Encrypt(T content)
        {
            var json = JsonSerializer.SerializeToUtf8Bytes(content);
            try
            {
                return ProtectedData.Protect(json, Entropy, DataProtectionScope.CurrentUser);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(json);
            }
        }

        public void Save(T content)
        {
            var data = Encrypt(content);
            var path = FullPath();
            var tmp = path + ".tmp";

            File.WriteAllBytes(tmp, data);
            if (File.Exists(path))
                File.Replace(tmp, path, null);
            else
                File.Move(tmp, path);
        }

        public T? Load(string? fileName = null)
        {
            var decrypted = ReadDecrypted(fileName);
            if (decrypted == null) return null;

            try
            {
                return JsonSerializer.Deserialize<T>(decrypted);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(decrypted);
            }
        }

        public List<T>? LoadAll(string? fileName = null)
        {
            var decrypted = ReadDecrypted(fileName);
            if (decrypted == null) return null;

            try
            {
                return JsonSerializer.Deserialize<List<T>>(decrypted);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(decrypted);
            }
        }

        public void Clear(string? fileName = null)
        {
            try
            {
                var path = FullPath(fileName);
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            }
            catch (IOException) { }
        }
    }
}