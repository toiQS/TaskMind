Console.WriteLine("Hello, World!");

var path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TaskMind");
Directory.CreateDirectory(path);
Console.WriteLine($"AppPath: {path}");


var localStorage = AppContext.BaseDirectory;
var slipstreamPath = localStorage.Split("\\");
int index = slipstreamPath.IndexOf("TaskMind");

// Không tìm thấy "TaskMind" -> dùng thư mục chạy app, tránh đường dẫn rỗng
string newPath = index >= 0
    ? string.Join("\\", slipstreamPath.Take(index + 1))
    : localStorage;

Console.WriteLine($"LocalStorage: {localStorage}");
