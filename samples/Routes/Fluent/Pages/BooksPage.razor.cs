using Microsoft.AspNetCore.Components;
using ModRouter.Navigation;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.FluentRoutes.Pages;

/// <summary>The book list. The filter lives in the address, so a reload or a shared link keeps it.</summary>
public partial class BooksPage
{
    /// <summary>The filter, from <c>?q=</c>.</summary>
    [Parameter]
    [SupplyParameterFromQuery(Name = "q")]
    public string? Q { get; set; }

    [Inject]
    NavigationManager Address { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    IEnumerable<Book> Shown => Catalog.Books.Where(b => string.IsNullOrEmpty(Q) || b.Title.Contains(Q, StringComparison.OrdinalIgnoreCase));

    void Filter(ChangeEventArgs change)
    {
        var text = change.Value as string;
        var url = Address.GetUriWithQueryParameter("q", string.IsNullOrEmpty(text) ? null : text);

        // Typing is not a page change: keep one history entry, and leave focus, scroll and announcements alone.
        Navigation.NavigateTo(url, new ModNavigationOptions { ReplaceHistory = true, Focus = false, Scroll = false, Announce = false });
    }
}
