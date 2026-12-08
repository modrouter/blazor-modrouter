using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ModRouter.Samples.FluidTransitions;

/// <summary>Changes the live settings. The router reads its options at each navigation.</summary>
public partial class Playground
{
    /// <summary>Raised when the phone should change reading direction.</summary>
    [Parameter]
    public EventCallback<bool> RightToLeftChanged { get; set; }

    [Inject]
    ModRouterOptions Options { get; set; } = default!;

    [Inject]
    IJSRuntime Js { get; set; } = default!;

    NavigationTransitionOptions Settings => Options.Transitions;

    double Duration
    {
        get => Settings.Duration?.TotalMilliseconds ?? 450;
        set => Settings.Duration = TimeSpan.FromMilliseconds(value);
    }

    static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);

    static double Number(ChangeEventArgs change, double fallback, double low, double high)
        => double.TryParse((string?)change.Value, CultureInfo.InvariantCulture, out var value) ? Math.Clamp(value, low, high) : fallback;

    async Task DebugAsync(bool on)
    {
        Settings.Debug = on;

        try
        {
            await using var module = await Js.InvokeAsync<IJSObjectReference>("import", "./demo.js");
            await module.InvokeVoidAsync("debug", on);
        }
        catch (JSException)
        {
            // The script did not load: there is no readout.
        }
    }
}
