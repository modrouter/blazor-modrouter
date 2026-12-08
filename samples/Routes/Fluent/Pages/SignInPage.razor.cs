using Microsoft.AspNetCore.Components;
using ModRouter.Navigation;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.FluentRoutes.Pages;

/// <summary>Signs in and goes back to where the visitor was heading.</summary>
public partial class SignInPage
{
    /// <summary>Where the guard turned the visitor away from.</summary>
    [Parameter]
    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    [Inject]
    SampleSession Session { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    void SignIn()
    {
        Session.SignIn("Ada");
        Navigation.NavigateTo(Local(ReturnUrl));
    }

    // Anyone can write a returnUrl into a link, so only a rooted path inside this app is followed. A browser reads "\" as
    // "/" and drops tabs and newlines, so neither may turn that path into "//another.site".
    static string Local(string? returnUrl)
        => returnUrl is ['/', ..] && returnUrl is not ['/', '/' or '\\', ..] && !returnUrl.Any(char.IsControl) ? returnUrl : "";
}
