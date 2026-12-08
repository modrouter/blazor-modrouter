using Microsoft.AspNetCore.Components;
using ModRouter.Components;

namespace ModRouter.Samples.FluidTransitions.Pages;

/// <summary>A screen whose loader takes a while: it moves in only once the data is there.</summary>
public partial class SlowScreen
{
    [CascadingParameter]
    ModRouteData? Data { get; set; }
}
