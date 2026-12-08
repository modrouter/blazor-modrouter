using ModRouter.Core.Guards;

namespace ModRouter.Samples.FluidTransitions.Pages;

/// <summary>A form that asks before it is left, so a swipe away from it springs back and asks.</summary>
public partial class ComposeScreen : IRouteNavigationLock
{
    string _message = "";
    bool _asking;
    TaskCompletionSource<bool>? _answer;

    /// <inheritdoc/>
    public async ValueTask<RouteLeaveResult> CanLeaveAsync(RouteLeaveContext context)
    {
        if (_message.Length == 0)
        {
            return RouteLeaveResult.Allow();
        }

        _answer?.TrySetResult(false);
        var answer = _answer = new TaskCompletionSource<bool>();
        _asking = true;
        StateHasChanged();

        using var registration = context.CancellationToken.Register(() => answer.TrySetResult(false));

        return await answer.Task ? RouteLeaveResult.Allow() : RouteLeaveResult.Cancel();
    }

    void Answer(bool discard)
    {
        _asking = false;
        _answer?.TrySetResult(discard);
    }
}
