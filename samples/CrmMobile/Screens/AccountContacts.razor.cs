using Microsoft.AspNetCore.Components;
using ModRouter.Crm.Crm.Routing;

namespace ModRouter.CrmMobile.Screens;

/// <summary>The people at an account.</summary>
public partial class AccountContacts
{
    [CascadingParameter]
    AccountView View { get; set; } = default!;
}
