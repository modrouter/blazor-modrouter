using Microsoft.AspNetCore.Components;

namespace ModRouter.Samples.MobileTransitions.Pages;

/// <summary>The books of one shelf.</summary>
public partial class ShelfScreen
{
    /// <summary>The shelf in the address.</summary>
    [Parameter]
    public string Shelf { get; set; } = "";

    Shelf? Found => Shelves.Find(Shelf);
}
