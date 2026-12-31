using Microsoft.Extensions.DependencyInjection;

namespace TaskMind.ApplicationLayers.Features;

public static class DependencyInjection
{
    public static IServiceCollection AddTaskMindApplication(this IServiceCollection services) =>
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
}
