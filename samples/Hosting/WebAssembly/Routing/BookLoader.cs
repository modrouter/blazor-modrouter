using ModRouter.Core.Loading;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.WebAssembly.Routing;

/// <summary>What the book page needs. <paramref name="LoadedIn"/> and <paramref name="LoadId"/> are there to show where and how often it loaded.</summary>
public sealed record BookDetails(Book? Book, Author? Author, string LoadedIn, string LoadId);

/// <summary>Loads a book before its page shows, with the pause a real query would have.</summary>
public sealed class BookLoader : IRouteLoader
{
    /// <inheritdoc />
    public async ValueTask<RouteLoadResult> LoadAsync(RouteLoadContext context)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(400), context.CancellationToken);

        var book = Catalog.FindBook(context.Parameters.Get<int>("id"));
        var author = book is null ? null : Catalog.FindAuthor(book.AuthorId);

        return RouteLoadResult.Create(new BookDetails(book, author, OperatingSystem.IsBrowser() ? "browser" : "server", Guid.NewGuid().ToString("N")[..6]));
    }
}
