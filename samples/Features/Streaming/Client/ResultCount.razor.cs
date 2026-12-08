using Microsoft.AspNetCore.Components;
using ModRouter.Core.Loading;

namespace ModRouter.Samples.Streaming;

/// <summary>How many results have arrived. A stream says when it changes, so anything can follow it, not only <c>ModStream</c>.</summary>
public sealed partial class ResultCount : IDisposable
{
    RouteStream<Hit>? _watched;

    /// <summary>The stream to count.</summary>
    [Parameter, EditorRequired]
    public RouteStream<Hit> Hits { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (ReferenceEquals(_watched, Hits))
        {
            return;
        }

        Dispose();
        _watched = Hits;
        _watched.Changed += OnChanged;
    }

    /// <summary>Stops following the stream.</summary>
    public void Dispose()
    {
        if (_watched is not null)
        {
            _watched.Changed -= OnChanged;
        }
    }

    // The event can come from any thread.
    void OnChanged() => _ = InvokeAsync(StateHasChanged);
}
