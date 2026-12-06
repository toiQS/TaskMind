Console.WriteLine("Hello, World!");

var pathApp = Directory.GetCurrentDirectory();

for (int i = 0; i < 4; i++)
{
    pathApp = Directory.GetParent(pathApp)!.FullName;
}
Console.WriteLine(pathApp);