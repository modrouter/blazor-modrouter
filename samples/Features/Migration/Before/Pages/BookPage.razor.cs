using Microsoft.AspNetCore.Components;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.Migration.Before.Pages;

/// <summary>One book.</summary>
public partial class BookPage
{
    /// <summary>The book number from the address.</summary>
    [Parameter]
    public int Id { get; set; }

    Book? Book => Catalog.FindBook(Id);
}
