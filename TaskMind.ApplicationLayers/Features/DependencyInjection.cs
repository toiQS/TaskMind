using Microsoft.Extensions.DependencyInjection;
using TaskMind.ApplicationLayers.Features.BackgroundServices.Assessments;
using TaskMind.ApplicationLayers.Features.BackgroundServices.Companies;
using TaskMind.ApplicationLayers.Features.BackgroundServices.Contracts;
using TaskMind.ApplicationLayers.Features.BackgroundServices.Recruitment;

namespace TaskMind.ApplicationLayers.Features;

public static class DependencyInjection
{
    public static IServiceCollection AddTaskMindApplication(this IServiceCollection services) =>
        services.AddHostedService<AssessmentLifecycleBackgroundService>()
            .AddHostedService<CompanyDissolutionBackgroundService>()
            .AddHostedService<ContractLifecycleBackgroundService>()
            .AddHostedService<RecruitmentLifecycleBackgroundService>()
            .AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
}
