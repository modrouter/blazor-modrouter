using ModRouter.Core.Guards;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.MarkupRoutes.Routing;

/// <summary>Sends a signed-out visitor to the sign-in page and remembers where they were going.</summary>
public sealed class SignedInGuard(SampleSession session) : IRouteGuard
{
    /// <inheritdoc />
    public ValueTask<RouteGuardResult> CanActivateAsync(RouteGuardContext context)
    {
        if (session.IsSignedIn)
        {
            return ValueTask.FromResult(RouteGuardResult.Allow());
        }

        var query = new Dictionary<string, object?> { ["returnUrl"] = new Uri(context.To).PathAndQuery };

        return ValueTask.FromResult(RouteGuardResult.RedirectToRoute("sign-in", query: query));
    }
}
