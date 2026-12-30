namespace TaskMind.ApplicationLayer.Models.Seedings
{
    public sealed record TypeInfo(string Name, string FullName, string Namespace, string? Base, bool IsClass, bool IsAbstract, List<string> Properties);

}
