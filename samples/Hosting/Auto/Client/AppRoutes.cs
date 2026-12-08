using ModRouter.Core.Definitions;

namespace ModRouter.Samples.Auto.Client;

/// <summary>The route table, said once: the server and the browser both build their router from it.</summary>
public static class AppRoutes
{
    /// <summary>Every <c>@page</c> component of this assembly is a route.</summary>
    public static void Configure(RouteMap routes) => routes.AddPages(typeof(AppRoutes).Assembly);
}
