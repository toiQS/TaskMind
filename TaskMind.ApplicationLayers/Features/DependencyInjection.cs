using Microsoft.Extensions.DependencyInjection;

namespace TaskMind.ApplicationLayers;

public static class DependencyInjection
{
    public static IServiceCollection AddTaskMindApplication(this IServiceCollection services) =>
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
}
