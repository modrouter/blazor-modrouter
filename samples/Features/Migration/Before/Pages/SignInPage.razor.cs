using Microsoft.AspNetCore.Components;

namespace ModRouter.Samples.Migration.Before.Pages;

/// <summary>Signs in and goes back to where the visitor was heading.</summary>
public partial class SignInPage
{
    /// <summary>Where the visitor was turned away from.</summary>
    [Parameter]
    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    [Inject]
    SessionAuthentication Authentication { get; set; } = default!;

    [Inject]
    NavigationManager Navigation { get; set; } = default!;

    void SignInAsReader() => SignIn("Ada");

    void SignInAsLibrarian() => SignIn("Mary", "librarian");

    void SignIn(string name, params string[] roles)
    {
        Authentication.SignIn(name, roles);
        Navigation.NavigateTo(Local(ReturnUrl));
    }

    // Anyone can write a returnUrl into a link, so only a rooted path inside this app is followed. A browser reads "\" as
    // "/" and drops tabs and newlines, so neither may turn that path into "//another.site".
    static string Local(string? returnUrl)
        => returnUrl is ['/', ..] && returnUrl is not ['/', '/' or '\\', ..] && !returnUrl.Any(char.IsControl) ? returnUrl : "";
}
