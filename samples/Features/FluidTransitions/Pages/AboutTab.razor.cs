using Microsoft.AspNetCore.Components;

namespace ModRouter.Samples.FluidTransitions.Pages;

/// <summary>The first tab.</summary>
public partial class AboutTab
{
    /// <summary>The person in the address.</summary>
    [Parameter]
    public int Id { get; set; }
}
