using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;

namespace ModRouter.Navigation;

/// <summary>
/// The scope's link to the browser half of live transitions (<c>mod-router-transitions.js</c>): the one import, the
/// history position of the latest navigation, and the calls the outlets make. A failure costs the animation, never a
/// navigation.
/// </summary>
internal sealed class TransitionRuntime(IJSRuntime js, IServiceProvider services) : IAsyncDisposable
{
    const string ModulePath = "./_content/ModRouter/mod-router-transitions.js";

    Task<IJSObjectReference?>? _module;
    ILogger? _logger;
    int _index;

    /// <summary>The history position of the latest prepared navigation; null before the first one.</summary>
    public TransitionNavigation? Navigation { get; private set; }

    /// <summary>True once the module is loaded: only then is a navigation prepared before it renders.</summary>
    public bool Ready => _module is { IsCompletedSuccessfully: true, Result: not null };

    ILogger Logger => _logger ??= Diagnostics.RouterLog.Guard(services.GetService<ILoggerFactory>()?.CreateLogger<TransitionRuntime>() ?? (ILogger)NullLogger.Instance);

    /// <summary>
    /// Called before the page of <paramref name="navigationId"/> renders: the browser notes where the old pages are and
    /// answers with the history entry now current.
    /// </summary>
    public async Task PrepareAsync(long navigationId)
    {
        if (await ModuleAsync() is not { } module)
        {
            return;
        }

        try
        {
            var index = await module.InvokeAsync<int>("prepare");
            Navigation = new TransitionNavigation(navigationId, index, _index);
            _index = index;
        }
        catch (Exception exception) when (IsBrowserFailure(exception))
        {
            Diagnostics.RouterLog.EffectsFailed(Logger, exception);
        }
    }

    /// <summary>Gives an outlet's wrapper its settings and, when there is one, the transition to run. False when it cannot.</summary>
    public async Task<bool> SyncAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] T>(
        ElementReference host, object spec, DotNetObjectReference<T> callback)
        where T : class
    {
        if (await ModuleAsync() is not { } module)
        {
            return false;
        }

        try
        {
            await module.InvokeVoidAsync("sync", host, spec, callback);

            return true;
        }
        catch (Exception exception) when (IsBrowserFailure(exception))
        {
            Diagnostics.RouterLog.EffectsFailed(Logger, exception);

            return false;
        }
    }

    /// <summary>An outlet went away: stop its animation and take its listeners off.</summary>
    public async Task DetachAsync(string hostId)
    {
        if (!Ready)
        {
            return;
        }

        try
        {
            await _module!.Result!.InvokeVoidAsync("detach", hostId);
        }
        catch (Exception exception) when (IsBrowserFailure(exception))
        {
            // The page or circuit is already gone.
        }
    }

    public Task<IJSObjectReference?> ModuleAsync() => _module ??= ImportAsync();

    public async ValueTask DisposeAsync()
    {
        if (Ready)
        {
            try
            {
                await _module!.Result!.DisposeAsync();
            }
            catch (Exception exception) when (IsBrowserFailure(exception))
            {
                // The page or circuit is already gone.
            }
        }
    }

    static bool IsBrowserFailure(Exception exception)
        => exception is JSException or JSDisconnectedException or OperationCanceledException or InvalidOperationException;

    async Task<IJSObjectReference?> ImportAsync()
    {
        try
        {
            return await js.InvokeAsync<IJSObjectReference>("import", ModulePath);
        }
        catch (Exception exception)
        {
            Diagnostics.RouterLog.JsModuleLoadFailed(Logger, exception);

            return null;
        }
    }
}
