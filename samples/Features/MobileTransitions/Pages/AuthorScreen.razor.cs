using Microsoft.AspNetCore.Components;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.MobileTransitions.Pages;

/// <summary>Who wrote a book of a shelf.</summary>
public partial class AuthorScreen
{
    /// <summary>The shelf in the address.</summary>
    [Parameter]
    public string Shelf { get; set; } = "";

    /// <summary>The book number in the address.</summary>
    [Parameter]
    public int Id { get; set; }

    Author? Author => Shelves.Find(Shelf)?.BookIds.Contains(Id) == true ? Catalog.FindAuthor(Catalog.FindBook(Id)!.AuthorId) : null;
}
