using Microsoft.AspNetCore.Components;
using ModRouter.Crm.Data;
using ModRouter.CrmMobile.Shell;
using ModRouter.Navigation;

namespace ModRouter.CrmMobile.Screens;

/// <summary>Where SignedInGuard sends a signed-out visitor.</summary>
public partial class SignInSheet
{
    /// <summary>The address the guard turned the visitor away from.</summary>
    [Parameter, SupplyParameterFromQuery(Name = "returnUrl")]
    public string? ReturnUrl { get; set; }

    [Inject]
    Session Session { get; set; } = default!;

    [Inject]
    AppStack Stack { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    void SignIn(Role role)
    {
        Session.SignInAs(role);

        Navigation.NavigateTo(Local(ReturnUrl), new ModNavigationOptions
        {
            ReplaceHistory = true,
            Transition = "sheet",
            TransitionDirection = NavigationTransitionDirection.Backward,
        });
    }

    // Anyone can write a returnUrl into a link, so only a path inside this app is followed. It is made relative to the
    // app's base, which is not "/" where the sample is published.
    string Local(string? returnUrl)
    {
        if (returnUrl is not ['/', ..] || returnUrl is ['/', '/' or '\\', ..] || returnUrl.Any(char.IsControl))
        {
            return string.Empty;
        }

        var baseUri = new Uri(Navigation.BaseUri);
        var basePath = baseUri.AbsolutePath;
        var relative = returnUrl.StartsWith(basePath, StringComparison.Ordinal) ? returnUrl[basePath.Length..] : returnUrl.TrimStart('/');

        // What is left once the prefix is gone can be an address of its own ("https://..." or "javascript:..."), so it is
        // resolved and checked again, and the address that was checked is the one followed.
        return Uri.TryCreate(baseUri, relative, out var target) && baseUri.IsBaseOf(target) ? target.AbsoluteUri : string.Empty;
    }
}
