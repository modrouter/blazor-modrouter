using Microsoft.AspNetCore.Components;

namespace ModRouter.Samples.StaticSsr.Pages;

/// <summary>Links to the endpoint that signs in and goes back to where the visitor was heading.</summary>
public partial class SignInPage
{
    /// <summary>Where the guard turned the visitor away from.</summary>
    [Parameter]
    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    string SignInUrl => "sign-in-as?returnUrl=" + Uri.EscapeDataString(ReturnUrl ?? "/");
}
