using Microsoft.AspNetCore.Components;

namespace ModRouter.Samples.Migration.Before;

/// <summary>Sends a signed-out visitor to the sign-in page and remembers where they were going.</summary>
public sealed class RedirectToSignIn : ComponentBase
{
    [Inject]
    NavigationManager Navigation { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        var wanted = "/" + Navigation.ToBaseRelativePath(Navigation.Uri);

        // Replacing the entry keeps Back from returning to the protected page, which would only redirect again.
        Navigation.NavigateTo("sign-in?returnUrl=" + Uri.EscapeDataString(wanted), replace: true);
    }
}
