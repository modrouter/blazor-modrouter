using ModRouter.Navigation;
using Microsoft.AspNetCore.Components;

namespace ModRouter.Components;

/// <summary>
/// Renders <see cref="ChildContent"/> while a navigation is in progress, but only once it has lasted longer than
/// <see cref="Delay"/>, so fast navigations never flash it. Place it in the layout. The old page stays visible while
/// guards and loaders run; this is how the user knows something is happening.
/// </summary>
public sealed partial class ModNavigationIndicator : ComponentBase, IDisposable
{
    /// <summary>The default <see cref="Delay"/>: 150 milliseconds.</summary>
    public static readonly TimeSpan DefaultDelay = TimeSpan.FromMilliseconds(150);

    /// <summary>How long a trickle bar takes to run to the end once the navigation commits (the stylesheet's transition is 200 ms).</summary>
    static readonly TimeSpan FinishTime = TimeSpan.FromMilliseconds(250);

    /// <summary>How long a finished trickle bar takes to fade (the stylesheet's transition is 300 ms).</summary>
    static readonly TimeSpan FadeTime = TimeSpan.FromMilliseconds(320);

    readonly object _gate = new();
    ITimer? _timer;
    Phase _phase;
    int _run;
    bool _disposed;

    /// <summary>Where the indicator is: not shown, moving, running to the end, or fading out.</summary>
    enum Phase
    {
        Hidden,
        Running,
        Done,
        Fading,
    }

    /// <summary>How long a navigation must last before the indicator shows. Zero shows it immediately.</summary>
    [Parameter]
    public TimeSpan Delay { get; set; } = DefaultDelay;

    /// <summary>
    /// The content shown while a navigation that outlasts <see cref="Delay"/> is in progress, such as a progress bar.
    /// Without it the indicator renders <c>&lt;div class="mod-navigation-progress" role="progressbar"&gt;</c>, a thin bar
    /// at the top of the page once <c>_content/ModRouter/mod-router.css</c> is included.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// True to draw the default bar as a trickle: it creeps towards 80% while the navigation runs, runs to the end when the
    /// new page commits and then fades, instead of sweeping until the navigation stops. The percentage is cosmetic, because
    /// nothing reports real progress. Ignored when <see cref="ChildContent"/> is set. The bar finishes only if it was shown,
    /// so a navigation that ends inside <see cref="Delay"/> still never flashes it.
    /// </summary>
    [Parameter]
    public bool Trickle { get; set; }

    /// <summary>The accessible name of the default progress bar (used only without <see cref="ChildContent"/>).</summary>
    [Parameter]
    public string Label { get; set; } = "Loading";

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    [Inject]
    TimeProvider TimeProvider { get; set; } = default!;

    string TrickleClass => _phase switch
    {
        Phase.Done => "mod-navigation-progress mod-navigation-progress-trickle mod-navigation-progress-done",
        Phase.Fading => "mod-navigation-progress mod-navigation-progress-trickle mod-navigation-progress-fade",
        _ => "mod-navigation-progress mod-navigation-progress-trickle mod-navigation-progress-run",
    };

    /// <summary>
    /// Subscribes to <c>INavigationService.NavigatingChanged</c> and takes the navigation state that is current right
    /// now.
    /// </summary>
    protected override void OnInitialized()
    {
        Navigation.NavigatingChanged += OnNavigatingChanged;
        Update();
    }

    /// <summary>Unsubscribes and stops the pending timer; a timer that fires afterwards does nothing.</summary>
    public void Dispose()
    {
        Navigation.NavigatingChanged -= OnNavigatingChanged;

        lock (_gate)
        {
            _disposed = true;
            _timer?.Dispose();
            _timer = null;
        }
    }

    void OnNavigatingChanged() => Update();

    void Update()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _timer?.Dispose();
            _timer = null;

            if (!Navigation.IsNavigating)
            {
                if (_phase == Phase.Running && Trickle && ChildContent is null)
                {
                    SetPhase(Phase.Done);
                    Schedule(FinishTime, Phase.Done);
                }
                else
                {
                    SetPhase(Phase.Hidden);
                }

                return;
            }

            if (_phase == Phase.Running)
            {
                return;
            }

            // A bar that is still finishing from the last navigation starts over at once: the delay is for a bar that is not there.
            if (Delay <= TimeSpan.Zero || _phase is Phase.Done or Phase.Fading)
            {
                _run++;
                SetPhase(Phase.Running);

                return;
            }

            _timer = TimeProvider.CreateTimer(_ => Show(), null, Delay, Timeout.InfiniteTimeSpan);
        }
    }

    void Show()
    {
        lock (_gate)
        {
            if (_disposed || !Navigation.IsNavigating)
            {
                return;
            }

            _run++;
            SetPhase(Phase.Running);
        }
    }

    /// <summary>Moves a finished bar on: from running to the end into the fade, from the fade out of sight.</summary>
    void Advance(Phase from, int run)
    {
        lock (_gate)
        {
            if (_disposed || _phase != from || _run != run)
            {
                return;
            }

            if (from == Phase.Done)
            {
                SetPhase(Phase.Fading);
                Schedule(FadeTime, Phase.Fading);
            }
            else
            {
                SetPhase(Phase.Hidden);
            }
        }
    }

    /// <summary>Must be called under <c>_gate</c>.</summary>
    void Schedule(TimeSpan after, Phase from)
    {
        var run = _run;
        _timer = TimeProvider.CreateTimer(_ => Advance(from, run), null, after, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Must be called under <c>_gate</c>; the render itself is marshaled onto the renderer's context.</summary>
    void SetPhase(Phase phase)
    {
        if (_phase == phase)
        {
            return;
        }

        _phase = phase;
        _ = InvokeAsync(StateHasChanged);
    }
}
