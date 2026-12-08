using ModRouter.Core.Loading;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.MarkupRoutes.Routing;

/// <summary>What the book page and its tabs need.</summary>
public sealed record BookDetails(Book? Book, Author? Author);

/// <summary>Loads a book before its page shows, with the pause a real query would have.</summary>
public sealed class BookLoader : IRouteLoader
{
    /// <inheritdoc />
    public async ValueTask<RouteLoadResult> LoadAsync(RouteLoadContext context)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(400), context.CancellationToken);

        var book = Catalog.FindBook(context.Parameters.Get<int>("id"));
        var author = book is null ? null : Catalog.FindAuthor(book.AuthorId);

        return RouteLoadResult.Create(new BookDetails(book, author));
    }
}
