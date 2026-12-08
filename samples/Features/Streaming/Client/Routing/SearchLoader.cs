using System.Web;
using ModRouter.Core.Loading;

namespace ModRouter.Samples.Streaming.Routing;

/// <summary>The search in the address. <paramref name="Words"/> is null when nothing was searched for yet.</summary>
public sealed record SearchRequest(string? Words, bool Breaks);

/// <summary>Reads the search from the address and hands the page a stream of results. It waits for nothing.</summary>
public sealed class SearchLoader(BookshopApi api) : IRouteLoader
{
    /// <inheritdoc />
    public ValueTask<RouteLoadResult> LoadAsync(RouteLoadContext context)
    {
        var query = HttpUtility.ParseQueryString(context.Query);
        var request = new SearchRequest(query["q"], query["breaks"] == "true");
        var result = RouteLoadResult.Create(request);

        if (request.Words is { } words)
        {
            // The router starts the stream when the page commits, and cancels it when the level is discarded:
            // leaving the page, or a search for something else.
            result.Stream("hits", api.SearchAsync(words, request.Breaks));
        }

        return ValueTask.FromResult(result);
    }
}
