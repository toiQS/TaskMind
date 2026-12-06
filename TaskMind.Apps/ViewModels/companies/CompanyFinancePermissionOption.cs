using System.Collections.ObjectModel;
using System.Globalization;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyFinancePermissionOption : ViewModelBase
{
    private readonly Action<Guid, bool> _updatePermission;
    private readonly bool _canBeManaged;
    private bool _hasAccess;

    public CompanyFinancePermissionOption(
        Guid userId,
        string name,
        string role,
        bool hasAccess,
        bool canBeManaged,
        Action<Guid, bool> updatePermission)
    {
        UserId = userId;
        Name = name;
        Role = role;
        _hasAccess = hasAccess;
        _canBeManaged = canBeManaged;
        _updatePermission = updatePermission ?? throw new ArgumentNullException(nameof(updatePermission));
    }

    public Guid UserId { get; }
    public string Name { get; }
    public string Role { get; }
    public bool CanBeManaged => _canBeManaged;

    public bool HasAccess
    {
        get => _hasAccess;
        set
        {
            if (_hasAccess == value)
                return;
            if (!CanBeManaged)
                throw new UnauthorizedAccessException("Chỉ quản trị viên khởi tạo ban đầu mới được cấp quyền tài chính.");

            _updatePermission(UserId, value);
            SetProperty(ref _hasAccess, value);
        }
    }
}
