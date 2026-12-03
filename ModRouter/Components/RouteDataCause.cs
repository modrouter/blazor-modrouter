namespace ModRouter.Components;

/// <summary>Why a level's loader ran to produce the data a component reads (<see cref="ModRouteData.Cause"/>).</summary>
public enum RouteDataCause
{
    /// <summary>A navigation (or a reload) activated the level or changed its route values: the user is looking at something new.</summary>
    Navigation,

    /// <summary><c>INavigationService.RevalidateAsync</c> reran the loader for the page already on screen (after a save, a refresh button).</summary>
    Revalidation,

    /// <summary>The router refreshed stale cached data by itself after showing it (<c>CacheFor</c> with a stale window).</summary>
    Background,
}
