using Microsoft.AspNetCore.Components;
using ModRouter.Crm.Data;
using ModRouter.CrmMobile.Shell;
using ModRouter.Navigation;

namespace ModRouter.CrmMobile.Screens;

/// <summary>Who is signed in and how the pretend network behaves. SignedInGuard stands in front of it.</summary>
public partial class SettingsScreen : IDisposable
{
    static readonly (Role Role, string Label)[] Roles = [(Role.Rep, "Sales Rep"), (Role.Manager, "Manager"), (Role.Admin, "Admin")];

    [Inject]
    Session Session { get; set; } = default!;

    [Inject]
    Network Network { get; set; } = default!;

    [Inject]
    AppStack Stack { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized() => Session.Changed += Changed;

    /// <inheritdoc />
    public void Dispose() => Session.Changed -= Changed;

    void Changed() => _ = InvokeAsync(StateHasChanged);

    void SignOut()
    {
        Session.SignInAs(Role.SignedOut);
        Navigation.ClearLoaderCache();
        Stack.SelectTab(AppTab.Home);
    }
}
