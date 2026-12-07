using ModRouter.Core.Guards;

namespace ModRouter.Samples.FluentRoutes.Routing;

/// <summary>The edit route's leave guard: unsaved text is not thrown away without asking.</summary>
public sealed class UnsavedChangesGuard(NoteDraft draft) : IRouteLeaveGuard
{
    /// <inheritdoc />
    public async ValueTask<RouteLeaveResult> CanDeactivateAsync(RouteLeaveContext context)
    {
        if (!draft.IsDirty)
        {
            return RouteLeaveResult.Allow();
        }

        if (!await draft.ConfirmDiscardAsync(context.CancellationToken))
        {
            return RouteLeaveResult.Cancel();
        }

        draft.Discard();

        return RouteLeaveResult.Allow();
    }
}
