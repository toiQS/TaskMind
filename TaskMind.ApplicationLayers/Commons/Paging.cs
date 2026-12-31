namespace TaskMind.ApplicationLayers.Commons;

public static class Paging
{
    public static (int Page, int Size) Normalize(int page, int pageSize) =>
        (Math.Clamp(page, 1, 100_000), Math.Clamp(pageSize, 1, 100));
}
