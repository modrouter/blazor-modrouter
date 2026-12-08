using Microsoft.AspNetCore.Components;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.MobileTransitions.Pages;

/// <summary>One book of a shelf.</summary>
public partial class BookScreen
{
    /// <summary>The shelf in the address.</summary>
    [Parameter]
    public string Shelf { get; set; } = "";

    /// <summary>The book number in the address.</summary>
    [Parameter]
    public int Id { get; set; }

    Book? Book => Shelves.Find(Shelf)?.BookIds.Contains(Id) == true ? Catalog.FindBook(Id) : null;
}
