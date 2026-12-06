Console.WriteLine("Hello, World!");

var path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TaskMind");
Directory.CreateDirectory(path);
Console.WriteLine($"AppPath: {path}");