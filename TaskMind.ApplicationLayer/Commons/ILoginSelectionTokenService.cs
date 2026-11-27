using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Commons;

public sealed record LoginSelection(Guid UserId, IReadOnlyCollection<AccountRole> Roles);

public interface ILoginSelectionTokenService
{
    string Create(Guid userId, IReadOnlyCollection<AccountRole> roles);
    bool TryValidate(string token, out LoginSelection selection);
}
