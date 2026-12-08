using ModRouter.Samples.Shared;

namespace ModRouter.Samples.MobileTransitions;

/// <summary>A shelf of the shop: what the first screen lists.</summary>
public sealed record Shelf(string Slug, string Name, int[] BookIds);

/// <summary>The shop's shelves. Only this sample has them.</summary>
public static class Shelves
{
    /// <summary>Every shelf.</summary>
    public static IReadOnlyList<Shelf> All { get; } =
    [
        new("gothic", "Gothic", [1, 4]),
        new("voyages", "Voyages", [2, 5]),
        new("drawing-room", "Drawing room", [3]),
    ];

    /// <summary>The shelf with this address, or null.</summary>
    public static Shelf? Find(string slug) => All.FirstOrDefault(shelf => shelf.Slug == slug);

    /// <summary>The book with this number if it is on that shelf, else null. The screens and the titles ask the same question.</summary>
    public static Book? FindBook(string slug, int id) => Find(slug)?.BookIds.Contains(id) == true ? Catalog.FindBook(id) : null;
}
