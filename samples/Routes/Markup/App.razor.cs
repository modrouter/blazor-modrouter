using ModRouter.Core.Matching;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.MarkupRoutes;

/// <summary>The root component: the router with its route table written as markup.</summary>
public partial class App
{
    static string BookTitle(RouteParameters values) => Catalog.FindBook(values.Get<int>("id"))?.Title ?? "No such book";
}
