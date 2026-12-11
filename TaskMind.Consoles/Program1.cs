//Console.WriteLine("Hello, World!");

//var path = Path.Combine(
//                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
//                "TaskMind");
//Directory.CreateDirectory(path);
//Console.WriteLine($"AppPath: {path}");


//var localStorage = AppContext.BaseDirectory;
//var slipstreamPath = localStorage.Split("\\");
//int index = slipstreamPath.IndexOf("TaskMind");

//// Không tìm thấy "TaskMind" -> dùng thư mục chạy app, tránh đường dẫn rỗng
//string newPath = index >= 0
//    ? string.Join("\\", slipstreamPath.Take(index + 1))
//    : localStorage;

//Console.WriteLine($"LocalStorage: {localStorage}");


using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

static class FileIdHelper
{
    [StructLayout(LayoutKind.Sequential)]
    private struct BY_HANDLE_FILE_INFORMATION
    {
        public uint FileAttributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME CreationTime;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastAccessTime;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWriteTime;
        public uint VolumeSerialNumber;
        public uint FileSizeHigh;
        public uint FileSizeLow;
        public uint NumberOfLinks;
        public uint FileIndexHigh;
        public uint FileIndexLow;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFileInformationByHandle(
        SafeFileHandle hFile, out BY_HANDLE_FILE_INFORMATION lpFileInformation);

    public static (uint VolumeSerial, ulong FileId) GetFileId(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);

        if (!GetFileInformationByHandle(fs.SafeFileHandle, out var info))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());

        ulong fileId = ((ulong)info.FileIndexHigh << 32) | info.FileIndexLow;
        return (info.VolumeSerialNumber, fileId);
    }
}


public static class Program1
{
    public static void Main()
    {
        var (volume, id) = FileIdHelper.GetFileId(@"D:\Coding\TaskMind\TaskMind.Consoles\Program.cs");
        Console.WriteLine($"Volume: {volume:X8}, FileId: {id}");

        // Dùng làm khóa duy nhất
        string key = $"{volume:X8}-{id:X16}";

        Console.WriteLine(key);
    }
}