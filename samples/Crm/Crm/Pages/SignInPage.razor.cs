using Microsoft.AspNetCore.Components;
using ModRouter.Crm.Data;
using ModRouter.Navigation;

namespace ModRouter.Crm.Crm.Pages;

/// <summary>The sign-in page, declared outside the CRM layout so it shows no navigation.</summary>
public partial class SignInPage
{
    /// <summary>The address the guard turned the visitor away from.</summary>
    [Parameter, SupplyParameterFromQuery(Name = "returnUrl")]
    public string? ReturnUrl { get; set; }

    [Inject]
    Session Session { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    void SignIn(Role role)
    {
        Session.SignInAs(role);

        Navigation.NavigateTo(Local(ReturnUrl));
    }

    // Anyone can write a returnUrl into a link, so only a rooted path inside this app is followed. A browser reads "\" as
    // "/" and drops tabs and newlines, so neither may turn that path into "//another.site".
    static string Local(string? returnUrl)
        => returnUrl is ['/', ..] && returnUrl is not ['/', '/' or '\\', ..] && !returnUrl.Any(char.IsControl) ? returnUrl : "/";
}
