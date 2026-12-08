using ModRouter.Navigation;
using ModRouter.BrowserTests.Features;
using Microsoft.AspNetCore.Components;

namespace ModRouter.BrowserTests.Pages;

public partial class LoginPage
{
    [Parameter]
    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    [Inject]
    SampleSession Session { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    void SignInAsUser() => SignIn(admin: false);

    void SignInAsAdmin() => SignIn(admin: true);

    // The guard's return URL is rooted (it includes the base path), so it resolves against the host, not the base.
    void SignIn(bool admin)
    {
        Session.SignIn(admin);
        Navigation.NavigateTo(Local(ReturnUrl));
    }

    // Anyone can write a returnUrl into a link, so only a rooted path inside this app is followed. A browser reads "\" as
    // "/" and drops tabs and newlines, so neither may turn that path into "//another.site".
    static string Local(string? returnUrl)
        => returnUrl is ['/', ..] && returnUrl is not ['/', '/' or '\\', ..] && !returnUrl.Any(char.IsControl) ? returnUrl : "";
}
