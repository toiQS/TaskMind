using System.Collections.ObjectModel;
using System.Globalization;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Admins;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public enum AdminWorkflowCreationMode
{
    None,
    Skill,
    SubscriptionInvoice
}

