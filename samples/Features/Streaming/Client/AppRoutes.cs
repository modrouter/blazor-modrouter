using ModRouter.Core.Definitions;
using ModRouter.Core.Loading;
using ModRouter.Samples.Streaming.Pages;
using ModRouter.Samples.Streaming.Routing;

namespace ModRouter.Samples.Streaming;

/// <summary>Every route of the app.</summary>
public static class AppRoutes
{
    /// <summary>Declares the routes.</summary>
    public static void Configure(RouteMap routes) => routes
        .Route("/", typeof(HomePage), name: "home", title: "Home")
        .Route("/books/{id:int}", typeof(BookPage), name: "book", title: "Book")
            .Loader<BookLoader>()
        // The search is in the query string, so the loader runs again when that changes.
        .Route("/search", typeof(SearchPage), name: "search", title: "Search")
            .Loader<SearchLoader>(RouteReloadPolicy.WhenParametersOrQueryChange);
}
