using Microsoft.AspNetCore.Components;
using ModRouter.Navigation;

namespace ModRouter.Samples.FluidTransitions.Pages;

/// <summary>One person, with tabs in an outlet of its own and a note that is this instance's own state.</summary>
public partial class PersonScreen
{
    string _note = "";

    /// <summary>The person in the address.</summary>
    [Parameter]
    public int Id { get; set; }

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    Person? Person => Directory.Find(Id);

    void Next() => Navigation.NavigateToRoute("person", new { id = Id % Directory.All.Count + 1 });

    // Navigations that overtake each other: each one picks up where the screen is.
    async Task RapidAsync()
    {
        var id = Id;

        for (var step = 0; step < 3; step++)
        {
            id = id % Directory.All.Count + 1;
            Navigation.NavigateToRoute("person", new { id });
            await Task.Delay(80);
        }
    }
}
