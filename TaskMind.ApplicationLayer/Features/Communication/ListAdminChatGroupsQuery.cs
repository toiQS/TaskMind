using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record AdminChatParticipantDto(Guid AccountId, string DisplayName, string Role);

public sealed record AdminChatGroupDto(
    Guid Id,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? LastMessageAtUtc,
    IReadOnlyCollection<AdminChatParticipantDto> Participants);

public sealed record AdminChatGroupPageDto(
    IReadOnlyCollection<AdminChatGroupDto> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record ListAdminChatGroupsQuery(string? Search, int Page, int PageSize)
    : IRequest<ServiceResult<AdminChatGroupPageDto>>;

public sealed class ListAdminChatGroupsHandler
    : IRequestHandler<ListAdminChatGroupsQuery, ServiceResult<AdminChatGroupPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListAdminChatGroupsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<AdminChatGroupPageDto>> Handle(
        ListAdminChatGroupsQuery query, CancellationToken ct)
    {
        if (await ChatRules.GetSystemAdmin(_db, _session, ct) is null)
            return ServiceResult<AdminChatGroupPageDto>.Forbidden();
        if (!ChatRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<AdminChatGroupPageDto>.Failure("Page hoặc PageSize không hợp lệ.");

        var chats = await _db.Chats.AsNoTracking()
            .Include(chat => chat.Members)
            .OrderByDescending(chat => chat.CreateAt)
            .ThenBy(chat => chat.Id)
            .ToListAsync(ct);
        var memberIds = chats.SelectMany(chat => chat.MemberIds).Distinct().ToArray();
        var accounts = new List<Account>();
        accounts.AddRange(await LoadAccounts(_db.Admins, memberIds, ct));
        accounts.AddRange(await LoadAccounts(_db.AdminCompanies, memberIds, ct));
        accounts.AddRange(await LoadAccounts(_db.AdminSchools, memberIds, ct));
        accounts.AddRange(await LoadAccounts(_db.Staffs, memberIds, ct));
        accounts.AddRange(await LoadAccounts(_db.Teachers, memberIds, ct));
        accounts.AddRange(await LoadAccounts(_db.Students, memberIds, ct));
        accounts.AddRange(await LoadAccounts(_db.Users, memberIds, ct));
        var accountsById = accounts.ToDictionary(account => account.Id);

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            chats = chats.Where(chat =>
                    chat.Id.ToString().Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    chat.MemberIds.Any(id => accountsById.TryGetValue(id, out var account) &&
                        (account.Profile.Email.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                         $"{account.Profile.FirstName} {account.Profile.LastName}"
                             .Contains(search, StringComparison.OrdinalIgnoreCase))))
                .ToList();
        }

        var totalCount = chats.Count;
        var pageChats = chats.Skip(skip).Take(query.PageSize).ToArray();
        var chatIds = pageChats.Select(chat => chat.Id).ToArray();
        var lastMessages = await _db.Messages.AsNoTracking()
            .Where(message => chatIds.Contains(message.ChatId))
            .GroupBy(message => message.ChatId)
            .Select(group => new { ChatId = group.Key, SentAtUtc = group.Max(message => message.SentAtUtc) })
            .ToDictionaryAsync(item => item.ChatId, item => (DateTime?)item.SentAtUtc, ct);

        var items = pageChats.Select(chat => new AdminChatGroupDto(
            chat.Id,
            chat.Status.ToString(),
            chat.CreateAt,
            lastMessages.TryGetValue(chat.Id, out var lastMessageAt) ? lastMessageAt : null,
            chat.MemberIds.Select(accountId =>
            {
                var account = accountsById[accountId];
                return new AdminChatParticipantDto(
                    accountId,
                    $"{account.Profile.FirstName} {account.Profile.LastName}".Trim(),
                    account.Role.ToString());
            }).ToArray())).ToArray();
        return ServiceResult<AdminChatGroupPageDto>.Success(
            new AdminChatGroupPageDto(items, query.Page, query.PageSize, totalCount));
    }

    private static async Task<IReadOnlyCollection<TAccount>> LoadAccounts<TAccount>(
        DbSet<TAccount> accounts, Guid[] accountIds, CancellationToken ct)
        where TAccount : Account =>
        await accounts.AsNoTracking().Include(account => account.Profile)
            .Where(account => accountIds.Contains(account.Id)).ToArrayAsync(ct);
}
