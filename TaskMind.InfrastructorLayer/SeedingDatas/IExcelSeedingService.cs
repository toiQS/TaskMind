namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public interface IExcelSeedingService
    {
        Task<bool> IsDatabaseEmptyAsync(CancellationToken cancellationToken = default);

        Task SeedAsync(CancellationToken cancellationToken = default);
    }
}
