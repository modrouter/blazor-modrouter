using ModRouter.Core.Compilation;

namespace ModRouter.Components;

/// <summary>
/// The binding checks of a compiled route table, for a unit test of the route table: <c>AddModRouter</c> runs <see cref="Validate"/>
/// at startup, and a test that only compiles the routes (<c>RouteCompiler.Compile</c>) can run both without a browser.
/// </summary>
public static class RouteBindingValidator
{
    /// <summary>
    /// The binding errors <c>AddModRouter</c> throws as <see cref="RouteBindingValidationException"/>: a route component that is not a
    /// component, a route value that can never be converted to its <c>[Parameter]</c>, an optional value bound to a non-nullable one.
    /// Empty when the table binds.
    /// </summary>
    public static IReadOnlyList<string> Validate(CompiledRouteTable table)
    {
        ArgumentNullException.ThrowIfNull(table);

        return new RouteComponentBinder().Validate(table);
    }

    /// <summary>
    /// Likely typos <see cref="Validate"/> cannot call errors: a route parameter that matches no <c>[Parameter]</c> of its component while
    /// the component declares a similarly named one that no route parameter feeds (<c>{CustomerId}</c> against <c>Id</c>). A route parameter
    /// is allowed to bind nothing, because a loader, a guard or a child level may read it, so these are advice. Empty when there are none.
    /// </summary>
    public static IReadOnlyList<string> FindUnbound(CompiledRouteTable table)
    {
        ArgumentNullException.ThrowIfNull(table);

        return new RouteComponentBinder().FindUnbound(table);
    }
}
