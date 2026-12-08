using Microsoft.AspNetCore.Components;
using ModRouter.Crm.Crm.Routing;

namespace ModRouter.CrmMobile.Screens;

/// <summary>The first segment of an account.</summary>
public partial class AccountOverview
{
    [CascadingParameter]
    AccountView View { get; set; } = default!;
}
