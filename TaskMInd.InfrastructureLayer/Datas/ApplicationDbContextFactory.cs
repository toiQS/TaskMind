using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using TaskMind.ApplicationLayers.Commons;

namespace TaskMInd.InfrastructureLayer.Datas;

public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        var searchDirectory = new DirectoryInfo(Directory.GetCurrentDirectory());
        string? apiDirectory = null;
        while (searchDirectory != null)
        {
            var candidate = Path.Combine(searchDirectory.FullName, "TaskMind.APIs");
            if (Directory.Exists(candidate))
            {
                apiDirectory = candidate;
                break;
            }
            searchDirectory = searchDirectory.Parent;
        }
        apiDirectory ??= Directory.GetCurrentDirectory();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(apiDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
        var connectionString = configuration.GetConnectionString("PostgreConnectString");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "ConnectionStrings:PostgreConnectString must be configured for EF Core design-time operations.");

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ApplicationDbContext(options, new NullCurrentSessionProvider(), new EphemeralDataProtectionProvider());
    }

    private sealed class NullCurrentSessionProvider : ICurrentSessionProvider
    {
        public Guid? GetUserId() => null;
        public LoginWorkspace? GetWorkspace() => null;
    }
}
