using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ModRouter.DevTools;

/// <summary>Turns the development tools on: <c>AddModRouterDevTools</c>.</summary>
public static class DevToolsServiceCollectionExtensions
{
    /// <summary>
    /// Lets <see cref="ModRouteInspector"/> render; without this call it renders nothing. Call it only in development, for
    /// example inside <c>if (builder.HostEnvironment.IsDevelopment())</c>. Calling it twice is harmless.
    /// </summary>
    public static IServiceCollection AddModRouterDevTools(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<DevToolsMarker>();

        return services;
    }
}

/// <summary>Registered by <see cref="DevToolsServiceCollectionExtensions.AddModRouterDevTools"/>; its presence is the opt-in.</summary>
internal sealed class DevToolsMarker;

/// <summary>The tabs of <see cref="ModRouteInspector"/>.</summary>
public enum InspectorTab
{
    /// <summary>The compiled route table as a tree, with the route on screen highlighted.</summary>
    Routes,

    /// <summary>How an address matches: every candidate route and why it won or lost.</summary>
    Explain,

    /// <summary>The recent navigations with their outcome and stage times.</summary>
    History,
}
