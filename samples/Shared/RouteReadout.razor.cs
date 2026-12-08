using Microsoft.AspNetCore.Components;
using ModRouter.Navigation;

namespace ModRouter.Samples.Shared;

/// <summary>One line saying which route is on screen: its name, its template and its parameters.</summary>
public sealed partial class RouteReadout : IDisposable
{
    [Inject]
    INavigationService Navigation { get; set; } = default!;

    string Text
    {
        get
        {
            if (Navigation.Current?.Chain is not { } chain)
            {
                return "none";
            }

            var parameters = chain.Leaf.Parameters.Values.Select(p => $"{p.Key}={p.Value}");

            return string.Join(" · ", new[] { chain.Leaf.RouteName ?? "(unnamed)", chain.MatchedTemplate }.Concat(parameters));
        }
    }

    /// <inheritdoc />
    protected override void OnInitialized() => Navigation.RouteStateChanged += OnStateChanged;

    /// <summary>Stops listening to the router.</summary>
    public void Dispose() => Navigation.RouteStateChanged -= OnStateChanged;

    void OnStateChanged(RouteState state) => _ = InvokeAsync(StateHasChanged);
}
