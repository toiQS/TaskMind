using System;
using System.Collections.Generic;
using System.Text;

namespace TaskMind.ApplicationLayer.Features.Files
{
    public static class FileSupport
    {
        public static string GetTranslationFile() =>
            Path.Combine(GetProjectDir("TaskMind.APIs"), "translations.json");

        public static string GetSolutionRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);

            while (dir != null && !dir.GetFiles("*.slnx").Any())
                dir = dir.Parent;

            return dir?.FullName
                ?? throw new DirectoryNotFoundException("Không tìm thấy file .slnx");
        }
        public static string GetProjectDir(string projectName)
        {
            var root = GetSolutionRoot();

            var csproj = Directory
                .EnumerateFiles(root, projectName + ".csproj", SearchOption.AllDirectories)
                .FirstOrDefault()
                ?? throw new FileNotFoundException($"Không tìm thấy project {projectName}");

            return Path.GetDirectoryName(csproj)!;
        }
    }
}