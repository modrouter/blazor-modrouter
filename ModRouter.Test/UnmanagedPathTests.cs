using ModRouter.Core.Compilation;

namespace ModRouter.Test;

/// <summary>
/// An unmanaged URL (a sign-in callback that rewrites the history itself) is rendered without guards or loaders, and the
/// router holds no location-changing handler while it is on screen: with one registered, Blazor's browser half reverts a
/// popstate it did not start with <c>history.go(-delta)</c>, which reloads the page when the delta is 0.
/// </summary>
[TestFixture]
public sealed class UnmanagedPathTests
{
    const string Base = "http://localhost/";

    static CompiledRouteTable Table() => Pipeline.Table(map => map
        .Route("/secure", typeof(OtherPage), name: "secure").Guard<AuthGuard>()
        .Route("/authentication/{action}", typeof(OtherPage), name: "authentication").Guard<AuthGuard>());

    static async Task<Pipeline> StartAsync(string uri, Action<ModRouterOptions>? configure = null)
    {
        var pipeline = Pipeline.Create(Table(), uri: uri, configure: configure);
        await pipeline.Coordinator.NavigateInitialAsync();

        return pipeline;
    }

    [Test]
    public async Task An_unmanaged_page_loaded_first_registers_no_handler_and_renders_without_guards()
    {
        using var p = await StartAsync(Base + "authentication/login-callback");

        Assert.That(p.Adapter.HandlerCount, Is.Zero);
        Assert.That(p.Current.Path, Is.EqualTo("/authentication/login-callback"));
        Assert.That(p.Current.Failure, Is.EqualTo(Navigation.RouteFailure.None));
        Assert.That(p.Current.Chain, Is.Not.Null);
        Assert.That(p.Guards.Calls, Is.Empty);
    }

    [Test]
    public async Task A_page_that_rewrites_the_history_itself_changes_nothing()
    {
        using var p = await StartAsync(Base + "authentication/login-callback#code=abc");
        var commits = p.Commits.Count;

        // What MSAL does: clear the fragment, which raises a location change for the same page.
        p.Adapter.RaiseLocationChanged(Base + "authentication/login-callback");

        Assert.That(p.Adapter.HandlerCount, Is.Zero);
        Assert.That(p.Commits, Has.Count.EqualTo(commits));
    }

    [Test]
    public async Task Leaving_an_unmanaged_page_prepares_the_target_and_takes_the_handler_again()
    {
        using var p = await StartAsync(Base + "authentication/login-callback");

        p.Adapter.RaiseLocationChanged(Base + "secure", intercepted: false);
        await Task.Yield();
        await p.Adapter.SettledAsync();

        Assert.That(p.Adapter.HandlerCount, Is.EqualTo(1));
        Assert.That(p.Current.Path, Is.EqualTo("/secure"));
    }

    [Test]
    public async Task Navigating_between_managed_and_unmanaged_pages_moves_the_handler_with_the_url()
    {
        using var p = await StartAsync(Base);

        Assert.That(p.Adapter.HandlerCount, Is.EqualTo(1));

        await p.GoAsync("authentication/login-callback");

        Assert.That(p.Current.Path, Is.EqualTo("/authentication/login-callback"));
        Assert.That(p.Guards.Calls, Is.Empty, "the guard of an unmanaged route never runs");
        Assert.That(p.Adapter.HandlerCount, Is.Zero);

        p.Adapter.RaiseLocationChanged(Base);
        await Task.Yield();

        Assert.That(p.Adapter.HandlerCount, Is.EqualTo(1));
    }

    [Test]
    public async Task A_managed_page_still_runs_its_guards()
    {
        using var p = await StartAsync(Base);

        await p.GoAsync("secure");

        Assert.That(p.Guards.Calls, Is.EqualTo(new[] { "auth@secure" }));
    }

    [Test]
    public async Task Clearing_the_list_manages_every_url()
    {
        using var p = await StartAsync(Base + "authentication/login-callback", options => options.UnmanagedPaths.Clear());

        Assert.That(p.Adapter.HandlerCount, Is.EqualTo(1));
        Assert.That(p.Guards.Calls, Is.EqualTo(new[] { "auth@authentication" }));
    }

    [Test]
    public async Task A_path_matches_whole_segments_only()
    {
        using var p = await StartAsync(Base, options => options.UnmanagedPaths.Add("/auth"));

        Assert.That(p.Adapter.HandlerCount, Is.EqualTo(1));

        await p.GoAsync("authentication/login-callback");

        Assert.That(p.Adapter.HandlerCount, Is.Zero, "the default entry still matches");

        using var q = await StartAsync(Base, options =>
        {
            options.UnmanagedPaths.Clear();
            options.UnmanagedPaths.Add("auth");
        });

        await q.GoAsync("authentication/login-callback");

        Assert.That(q.Adapter.HandlerCount, Is.EqualTo(1), "'auth' is not a prefix of the segment 'authentication'");
        Assert.That(q.Guards.Calls, Is.EqualTo(new[] { "auth@authentication" }));
    }

    [Test]
    public void The_default_unmanaged_path_is_the_authentication_callback()
        => Assert.That(new ModRouterOptions().UnmanagedPaths, Is.EqualTo(new[] { "/authentication/" }));

    [Test]
    public void An_empty_or_root_unmanaged_path_fails_at_startup([Values("", " ", "/")] string path)
        => Assert.Throws<ArgumentException>(() => new Microsoft.Extensions.DependencyInjection.ServiceCollection()
            .AddModRouter(configure: options => options.UnmanagedPaths.Add(path)));

    [TestCase("{tenant}/admin", "authentication/admin")]
    [TestCase("{*slug}", "authentication/secret/page")]
    public async Task A_route_that_only_matches_an_unmanaged_url_through_a_parameter_keeps_its_guards(string template, string uri)
    {
        var table = Pipeline.Table(map => map.Route("/" + template, typeof(OtherPage), name: "protected").Guard<AuthGuard>());
        using var p = Pipeline.Create(table, uri: Base + uri);

        await p.Coordinator.NavigateInitialAsync();

        Assert.That(p.Guards.Calls, Is.Not.Empty);
    }
}
