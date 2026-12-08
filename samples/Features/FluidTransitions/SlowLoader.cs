using ModRouter.Core.Loading;

namespace ModRouter.Samples.FluidTransitions;

/// <summary>Takes its time, to show that the old screen waits for the data before anything moves.</summary>
public sealed class SlowLoader : IRouteLoader
{
    /// <inheritdoc/>
    public async ValueTask<RouteLoadResult> LoadAsync(RouteLoadContext context)
    {
        await Task.Delay(TimeSpan.FromSeconds(1.2), context.CancellationToken);

        return RouteLoadResult.Create("The report is ready.");
    }
}
