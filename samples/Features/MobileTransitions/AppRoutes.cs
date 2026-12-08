using ModRouter.Core.Definitions;
using ModRouter.Core.Matching;
using ModRouter.Samples.MobileTransitions.Pages;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.MobileTransitions;

/// <summary>
/// Every route, as one tree: each screen is under the screen it was reached from, so the router knows what is "up" from
/// anywhere.
/// </summary>
public static class AppRoutes
{
    /// <summary>Declares the routes.</summary>
    public static void Configure(RouteMap routes) => routes
        .Route("/", typeof(Level), title: "Bookshop", children: root => root
            .Index(typeof(ShelvesScreen), name: "shelves")
            .Route("shelves/{shelf}", typeof(Level), ShelfTitle, children: shelf => shelf
                .Index(typeof(ShelfScreen), name: "shelf")
                .Route("{id:int}", typeof(Level), BookTitle, children: book => book
                    .Index(typeof(BookScreen), name: "book")
                    .Route("author", typeof(AuthorScreen), name: "author", title: "Author"))))
        // One name for the whole tree. phone.css says what "push" looks like, forward and back.
        .Transition("push");

    static string ShelfTitle(RouteParameters values) => Shelves.Find(values.Get<string>("shelf"))?.Name ?? "No such shelf";

    static string BookTitle(RouteParameters values) => Catalog.FindBook(values.Get<int>("id"))?.Title ?? "No such book";
}
