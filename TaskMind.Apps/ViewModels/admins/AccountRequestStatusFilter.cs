using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Admins;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed record AccountRequestStatusFilter(AdminAccountRequestStatus? Status, string Label);

