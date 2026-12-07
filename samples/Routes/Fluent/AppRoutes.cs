using ModRouter.Core.Definitions;
using ModRouter.Core.Matching;
using ModRouter.Samples.FluentRoutes.Pages;
using ModRouter.Samples.FluentRoutes.Routing;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.FluentRoutes;

/// <summary>Every route of the app, in one place.</summary>
public static class AppRoutes
{
    /// <summary>Declares the routes. A method after a route (<c>.Guard</c>, <c>.Loader</c>) belongs to that route.</summary>
    public static void Configure(RouteMap routes) => routes
        .Route("/", typeof(HomePage), name: "home", title: "Home")

        // Children render in their parent's <ModRouterOutlet />. The alias /library covers them too.
        .Route("/books", typeof(BooksSection), title: "Books", aliases: ["/library"], children: books => books
            .Index(typeof(BooksPage), name: "books")
            // Only the map and markup can compute a title.
            .Route("{id:int}", typeof(BookPage), BookTitle, name: "book", children: book => book
                .Index(typeof(BookOverviewPage))
                .Route("author", typeof(BookAuthorPage), name: "book-author", title: "Author")
                .Route("edit", typeof(BookEditPage), name: "book-edit", title: "Edit note")
                    .LeaveGuard<UnsavedChangesGuard>())
                .Loader<BookLoader>())

        // A group has no address of its own: it shares one guard between routes with no common path.
        .Group(typeof(MembersSection), members => members
            .Route("account", typeof(AccountPage), name: "account", title: "Account")
            .Route("orders", typeof(OrdersPage), name: "orders", title: "Orders"))
            .Guard<SignedInGuard>()

        .Route("/sign-in", typeof(SignInPage), name: "sign-in", title: "Sign in")

        // An old address that forwards to a route by name.
        .Redirect("/shop/{id:int}", "book");

    static string BookTitle(RouteParameters values) => Catalog.FindBook(values.Get<int>("id"))?.Title ?? "No such book";
}
