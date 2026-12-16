using Microsoft.Extensions.DependencyInjection;

namespace TaskMind.ApplicationLayer.Commons;

public static class DependencyInjection
{
    public static IServiceCollection AddTaskMindApplication(this IServiceCollection services)
    {
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        return services;
    }
}
