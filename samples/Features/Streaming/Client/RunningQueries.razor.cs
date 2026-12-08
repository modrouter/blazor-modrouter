using Microsoft.AspNetCore.Components;

namespace ModRouter.Samples.Streaming;

/// <summary>Asks the server twice a second how many queries it is running.</summary>
public sealed partial class RunningQueries : IDisposable
{
    readonly CancellationTokenSource _stop = new();
    int _running;

    [Inject]
    BookshopApi Api { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized() => _ = PollAsync(_stop.Token);

    /// <summary>Stops asking.</summary>
    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
    }

    async Task PollAsync(CancellationToken stop)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(500));

        try
        {
            while (await timer.WaitForNextTickAsync(stop))
            {
                try
                {
                    _running = await Api.RunningAsync(stop);
                    StateHasChanged();
                }
                catch (Exception) when (!stop.IsCancellationRequested)
                {
                    // The server is away, slow or talking nonsense: keep the last number and ask again.
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The layout is gone.
        }
    }
}
