using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyContractPermissionOption : ViewModelBase
{
    private readonly Action<Guid, bool> _updatePermission;
    private bool _hasAccess;

    public CompanyContractPermissionOption(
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
        CanBeManaged = canBeManaged;
        _updatePermission = updatePermission ?? throw new ArgumentNullException(nameof(updatePermission));
    }

    public Guid UserId { get; }
    public string Name { get; }
    public string Role { get; }
    public bool CanBeManaged { get; }

    public bool HasAccess
    {
        get => _hasAccess;
        set
        {
            if (_hasAccess == value)
                return;
            if (!CanBeManaged)
                throw new UnauthorizedAccessException("Chỉ người đăng ký công ty mới được cấp quyền khởi tạo hợp đồng.");

            _updatePermission(UserId, value);
            SetProperty(ref _hasAccess, value);
        }
    }
}
