using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Text;
using TaskMind.Apps.Models.Admins;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed record AccountStatusChoice(AdminAccountStatus Status, string Label);

