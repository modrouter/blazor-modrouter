using ModRouter.Core.Loading;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.Streaming.Routing;

/// <summary>The data the book page waits for. Null when there is no such book.</summary>
public sealed record BookView(Book? Book);

/// <summary>Waits for the book, and defers everything slow.</summary>
public sealed class BookLoader(BookshopApi api, FlakyPrice price) : IRouteLoader
{
    /// <inheritdoc />
    public async ValueTask<RouteLoadResult> LoadAsync(RouteLoadContext context)
    {
        var id = context.Parameters.Get<int>("id");

        // Critical data: the navigation waits for it, under the navigation's token.
        var book = await api.BookAsync(id, context.CancellationToken);
        var result = RouteLoadResult.Create(new BookView(book));

        if (book is null)
        {
            return result;
        }

        // Deferred values outlive the navigation, so they take the lifetime token: it is canceled when the visitor leaves.
        var lifetime = context.LifetimeToken;

        return result
            .Defer("author", api.AuthorAsync(id, lifetime))
            .Defer("price", api.PriceAsync(id, price.Fails(id), lifetime))
            .Defer("stock", api.StockAsync(id, lifetime))
            .Defer("reviews", api.ReviewsAsync(id, lifetime));
    }
}
