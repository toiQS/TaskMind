using Microsoft.Extensions.DependencyInjection;
using TaskMind.ApplicationLayers.Features.BackgroundServices.Contracts;

namespace TaskMind.ApplicationLayers.Features;

public static class DependencyInjection
{
    public static IServiceCollection AddTaskMindApplication(this IServiceCollection services) =>
        services.AddHostedService<ContractLifecycleBackgroundService>()
            .AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
}
