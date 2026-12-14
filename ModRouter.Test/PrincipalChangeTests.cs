using System.Security.Claims;
using Bunit;
using ModRouter.Components;
using ModRouter.Core.Compilation;
using ModRouter.Core.Definitions;
using ModRouter.Core.Loading;
using ModRouter.Navigation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using static ModRouter.Test.ComponentTestKit;

namespace ModRouter.Test;

/// <summary>
/// One user never sees another's: when the signed-in principal changes without a page reload, cached and reused loader
/// data is dropped, loaders run again and kept pages are retired. A token refresh, which changes only the timing claims
/// of a token, changes nothing.
/// </summary>
[TestFixture]
public sealed class PrincipalChangeTests
{
    static ClaimsPrincipal User(string name, string expires = "1000")
        => Users.Authenticated(new Claim(ClaimTypes.Name, name), new Claim("exp", expires));

    /// <summary>Returns the name of the user it ran for.</summary>
    sealed class WhoLoader(AuthenticationStateProvider provider) : IRouteLoader
    {
        public static int Runs { get; set; }

        public static TaskCompletionSource? Gate { get; set; }

        public async ValueTask<RouteLoadResult> LoadAsync(RouteLoadContext context)
        {
            Runs++;
            var name = (await provider.GetAuthenticationStateAsync()).User.Identity?.Name ?? "nobody";

            if (Gate is { } gate)
            {
                await gate.Task.WaitAsync(context.CancellationToken);
            }

            return RouteLoadResult.Create(name);
        }
    }

    /// <summary>Holds the navigation while its gate is set.</summary>
    sealed class SlowLoader : IRouteLoader
    {
        public static int Runs { get; set; }

        public static TaskCompletionSource? Gate { get; set; }

        public async ValueTask<RouteLoadResult> LoadAsync(RouteLoadContext context)
        {
            Runs++;

            if (Gate is { } gate)
            {
                await gate.Task.WaitAsync(context.CancellationToken);
            }

            return RouteLoadResult.Create("member");
        }
    }

    static void Routes(RouteMap map) => map
        .Route("/", typeof(HomePage), name: "home")
        .Route("/team", typeof(OtherPage), name: "team", children: team => team
            .Route("{id:int}", typeof(OtherPage), name: "member").Loader<SlowLoader>()).Loader<WhoLoader>()
        .Route("/account", typeof(OtherPage), name: "account").Loader<WhoLoader>()
        .Route("/cached", typeof(OtherPage), name: "cached").Loader<WhoLoader>().CacheFor(TimeSpan.FromHours(1));

    FakeAuthenticationStateProvider _provider = default!;
    ServiceProvider _services = default!;
    FakeNavigationAdapter _adapter = default!;
    RouteStateStore _store = default!;
    NavigationCoordinator _coordinator = default!;
    IDisposable? _lease;

    [SetUp]
    public void SetUp()
    {
        WhoLoader.Runs = 0;
        WhoLoader.Gate = null;
        SlowLoader.Runs = 0;
        SlowLoader.Gate = null;
        _provider = new FakeAuthenticationStateProvider(User("alice"));
    }

    [TearDown]
    public void TearDown()
    {
        WhoLoader.Gate?.TrySetResult();
        SlowLoader.Gate?.TrySetResult();
        _lease?.Dispose();
        _services?.Dispose();
    }

    /// <summary>An application stage that refuses every reload.</summary>
    sealed class NoReloadStage : INavigationStage
    {
        public ValueTask<StageResult> RunAsync(RouteNavigationContext context)
            => ValueTask.FromResult(context.Trigger == NavigationTrigger.Reload ? StageResult.Cancel : StageResult.Continue);
    }

    async Task StartAsync(string uri, INavigationStage? stage = null)
    {
        var services = new ServiceCollection();
        services.AddTestAuthorization(_provider);
        services.AddSingleton<AuthenticationStateProvider>(_provider);
        services.AddSingleton(new LoaderCache(new ModRouterOptions(), TimeProvider.System));
        _services = services.BuildServiceProvider();
        var map = RouteMap.Create();
        Routes(map);
        _adapter = new FakeNavigationAdapter("http://localhost/", uri) { ExecuteNavigateTo = true };
        _store = new RouteStateStore();
        _coordinator = new NavigationCoordinator(_adapter, _store, RouteTestKit.Frozen(RouteCompiler.Compile(map.Build())), new RouteComponentBinder(), _services, new ModRouterOptions(), stage is null ? [] : [stage], NullLoggerFactory.Instance);
        _lease = _coordinator.Attach();
        await _coordinator.NavigateInitialAsync();
    }

    async Task ChangeUserAsync(ClaimsPrincipal user)
    {
        _provider.User = user;
        _provider.Notify();
        await _coordinator.AuthorizationRecheck;
        await _adapter.SettledAsync();
        await _coordinator.AuthorizationRecheck;
    }

    async Task GoAsync(string uri)
    {
        await _adapter.NavigateAsync(uri, intercepted: true);
        await _adapter.SettledAsync();
    }

    object? Data => _store.Current!.LevelData[0]!.Data;

    [TestCase("account")]
    [TestCase("cached")]
    public async Task Switching_user_reloads_the_data_on_screen(string uri)
    {
        await StartAsync("http://localhost/" + uri);

        await ChangeUserAsync(User("bob"));

        Assert.That(Data, Is.EqualTo("bob"));
    }

    [Test]
    public async Task A_token_refresh_reloads_nothing()
    {
        await StartAsync("http://localhost/account");

        await ChangeUserAsync(User("alice", expires: "2000"));

        Assert.That(WhoLoader.Runs, Is.EqualTo(1));
    }

    [Test]
    public async Task Cached_data_of_the_previous_user_is_not_served()
    {
        await StartAsync("http://localhost/cached");
        await GoAsync("/");

        await ChangeUserAsync(User("bob"));
        await GoAsync("cached");

        Assert.That(Data, Is.EqualTo("bob"));
    }

    [Test]
    public async Task A_load_that_finishes_after_the_user_changed_is_not_cached()
    {
        await StartAsync("http://localhost/");
        var gate = WhoLoader.Gate = new TaskCompletionSource();
        var navigation = _adapter.NavigateAsync("cached", intercepted: true);
        await EventuallyAsync(() => WhoLoader.Runs, Is.EqualTo(1));

        await ChangeUserAsync(User("bob"));
        WhoLoader.Gate = null;
        await _adapter.NavigateAsync("/", intercepted: true);
        gate.TrySetResult();
        await navigation;
        await _adapter.SettledAsync();
        await GoAsync("cached");

        Assert.That(Data, Is.EqualTo("bob"));
    }

    /// <summary>The first level's data of every state committed from now on.</summary>
    List<object?> Committed()
    {
        var shown = new List<object?>();
        _store.Changed += state => shown.Add(state.LevelData.Count > 0 ? state.LevelData[0]?.Data : null);

        return shown;
    }

    async Task SettleAsync()
    {
        await _adapter.SettledAsync();
        await _coordinator.AuthorizationRecheck;
        await _adapter.SettledAsync();
    }

    [Test]
    public async Task A_navigation_that_overlaps_a_user_change_reuses_nothing_of_the_previous_user()
    {
        await StartAsync("http://localhost/team/1");
        var gate = SlowLoader.Gate = new TaskCompletionSource();
        var navigation = _adapter.NavigateAsync("team/2", intercepted: true);
        await EventuallyAsync(() => SlowLoader.Runs, Is.EqualTo(2));
        var shown = Committed();

        await ChangeUserAsync(User("bob"));
        gate.TrySetResult();
        await navigation;
        await SettleAsync();

        Assert.That(shown, Is.Not.Empty.And.All.EqualTo("bob"));
        Assert.That(_store.Current!.Path, Is.EqualTo("/team/2"));
    }

    [Test]
    public async Task A_navigation_waits_for_an_identity_that_is_still_being_read_before_it_shows_data()
    {
        await StartAsync("http://localhost/team/1");
        var gate = SlowLoader.Gate = new TaskCompletionSource();
        var navigation = _adapter.NavigateAsync("team/2", intercepted: true);
        await EventuallyAsync(() => SlowLoader.Runs, Is.EqualTo(2));
        var shown = Committed();

        var identity = new TaskCompletionSource<AuthenticationState>();
        _provider.User = User("bob");
        _provider.Pending = identity.Task;
        _provider.Notify();
        gate.TrySetResult();
        await Task.Delay(50);

        Assert.That(shown, Is.Empty, "nothing commits while it is unknown whose data it is");

        _provider.Pending = null;
        identity.SetResult(new AuthenticationState(User("bob")));
        await navigation;
        await SettleAsync();

        Assert.That(shown, Is.Not.Empty.And.All.EqualTo("bob"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task A_prepared_navigation_the_user_change_overtakes_commits_nothing_of_the_previous_user(bool onNavigate)
    {
        await StartAsync("http://localhost/team/1");
        var hold = new TaskCompletionSource();
        List<object?> shown = [];

        async Task SwitchAsync()
        {
            shown = Committed();
            _provider.User = User("bob");
            _provider.Notify();
            await _coordinator.AuthorizationRecheck;
        }

        if (onNavigate)
        {
            // The location has changed and OnNavigateAsync is running.
            _coordinator.OnNavigate = (_, token) => hold.Task.WaitAsync(token);
            await _adapter.NavigateAsync("team/2", intercepted: true);
            await SwitchAsync();
            _coordinator.OnNavigate = null;
            hold.SetResult();
        }
        else
        {
            // Prepared and allowed, with the location not changed yet.
            using var after = _adapter.RegisterLocationChanging(async _ =>
            {
                if (_provider.User.Identity!.Name == "alice")
                {
                    await SwitchAsync();
                }

                return LocationChangingDecision.Allow;
            });
            await _adapter.NavigateAsync("team/2", intercepted: true);
        }

        await EventuallyAsync(() => _store.Current!.Path, Is.EqualTo("/team/2"));
        await SettleAsync();

        Assert.That(shown, Is.Not.Empty.And.All.EqualTo("bob"));
        Assert.That(_store.IsNavigating, Is.False);
    }

    [Test]
    public async Task A_held_navigation_still_commits_when_the_reload_for_the_new_user_is_refused()
    {
        await StartAsync("http://localhost/team/1", new NoReloadStage());
        var hold = new TaskCompletionSource();
        _coordinator.OnNavigate = (_, token) => hold.Task.WaitAsync(token);
        await _adapter.NavigateAsync("team/2", intercepted: true);

        _provider.User = User("bob");
        _provider.Notify();
        _coordinator.OnNavigate = null;
        hold.SetResult();
        await SettleAsync();

        Assert.That(_store.Current!.Path, Is.EqualTo("/team/2"), "the page matches the location");
        Assert.That(_store.IsNavigating, Is.False);
    }

    [Test]
    public async Task A_revalidation_the_user_change_overtakes_commits_nothing()
    {
        await StartAsync("http://localhost/account");
        var gate = WhoLoader.Gate = new TaskCompletionSource();
        var revalidation = _coordinator.RevalidateAsync(background: false);
        await EventuallyAsync(() => WhoLoader.Runs, Is.EqualTo(2));
        var shown = Committed();

        WhoLoader.Gate = null;
        await ChangeUserAsync(User("bob"));
        gate.TrySetResult();
        var result = await revalidation;
        await SettleAsync();

        Assert.That(result.Status, Is.Not.EqualTo(NavigationStatus.Succeeded));
        Assert.That(shown, Is.Not.Empty.And.All.EqualTo("bob"));
    }

    [Test]
    public async Task A_revalidation_is_refused_while_a_new_identity_is_being_read()
    {
        await StartAsync("http://localhost/account");
        var identity = new TaskCompletionSource<AuthenticationState>();
        _provider.User = User("bob");
        _provider.Pending = identity.Task;
        _provider.Notify();

        var revalidation = _coordinator.RevalidateAsync(background: false);
        var runs = WhoLoader.Runs;
        _provider.Pending = null;
        identity.SetResult(new AuthenticationState(User("bob")));
        await SettleAsync();

        Assert.That((await revalidation).Status, Is.EqualTo(NavigationStatus.Cancelled));
        Assert.That(runs, Is.EqualTo(1), "no loader ran for the refused revalidation");
    }
}

/// <summary>A layout with a named outlet beside the page.</summary>
public sealed class SideLayoutProbe : LayoutComponentBase
{
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Body);
        builder.OpenComponent<ModRouterOutlet>(1);
        builder.AddComponentParameter(2, nameof(ModRouterOutlet.Name), "side");
        builder.CloseComponent();
    }
}

/// <summary>The same promise for the pages on screen and the pages an outlet keeps: the next user gets new instances, and none of the old DOM.</summary>
[TestFixture]
public sealed class PrincipalChangePageTests
{
    BunitContext _ctx = default!;
    FakeNavigationAdapter _adapter = default!;
    FakeAuthenticationStateProvider _provider = default!;

    [SetUp]
    public void SetUp()
    {
        Probes.Reset();
        _ctx = new BunitContext();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _provider = new FakeAuthenticationStateProvider(Users.Authenticated(new Claim(ClaimTypes.Name, "alice")));
    }

    [TearDown]
    public async Task TearDown() => await _ctx.DisposeAsync();

    IRenderedComponent<Components.ModRouter> Mount(bool transitions, string uri = "counter/1", Type? layout = null)
    {
        _ctx.Services.AddTestAuthorization(_provider);
        _ctx.Services.AddModRouter(
            map => map
                .Route("/", typeof(HomeProbe), name: "home")
                .Route("/counter/{id:int}", typeof(KeepProbe), name: "counter").KeepAlive(2)
                .Route("/plain/{id:int}", typeof(KeepProbe), name: "plain")
                .Route("/slotted/{id:int}", typeof(HomeProbe), name: "slotted").Slot("side", typeof(KeepProbe)),
            options =>
            {
                options.Transitions.Enabled = transitions;
                options.Transitions.EnableSwipeBack = false;
            });
        _adapter = new FakeNavigationAdapter("http://localhost/", "http://localhost/" + uri) { ExecuteNavigateTo = true };
        _ctx.Services.AddSingleton<INavigationPlatformAdapter>(_adapter);

        return _ctx.Render<Components.ModRouter>(p => p.Add(r => r.DefaultLayout, layout ?? typeof(MainLayoutProbe)));
    }

    async Task GoAsync(string uri)
    {
        await _adapter.NavigateAsync(uri, intercepted: true);
        await _adapter.SettledAsync();
    }

    Task SwitchUserAsync() => ChangeUserAsync(Users.Authenticated(new Claim(ClaimTypes.Name, "bob")));

    async Task ChangeUserAsync(ClaimsPrincipal user)
    {
        var coordinator = _ctx.Services.GetRequiredService<NavigationCoordinator>();
        await _ctx.Renderer.Dispatcher.InvokeAsync(async () =>
        {
            _provider.User = user;
            _provider.Notify();
            await coordinator.AuthorizationRecheck;
        });
    }

    static IReadOnlyList<string> Counts(IRenderedComponent<Components.ModRouter> cut)
        => [.. All(cut, ".keep .count").Select(e => e.TextContent)];

    static void Increment(IRenderedComponent<Components.ModRouter> cut) => cut.Find(".keep .inc").Click();

    [TestCase(false)]
    [TestCase(true)]
    public async Task A_hidden_kept_page_is_dropped_when_the_user_changes(bool transitions)
    {
        var cut = Mount(transitions);
        await EventuallyAsync(() => Counts(cut), Has.Count.EqualTo(1));
        Increment(cut);
        await GoAsync("/");
        await EventuallyAsync(() => Counts(cut), Is.EqualTo(new[] { "1:1" }));

        await SwitchUserAsync();

        await EventuallyAsync(() => Counts(cut), Is.Empty);
        await GoAsync("counter/1");
        await EventuallyAsync(() => Counts(cut), Is.EqualTo(new[] { "1:0" }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task The_kept_page_on_screen_starts_over_when_the_user_changes(bool transitions)
    {
        var cut = Mount(transitions);
        await EventuallyAsync(() => Counts(cut), Has.Count.EqualTo(1));
        Increment(cut);
        await EventuallyAsync(() => Counts(cut), Is.EqualTo(new[] { "1:1" }));

        await SwitchUserAsync();

        await EventuallyAsync(() => Counts(cut), Is.EqualTo(new[] { "1:0" }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task A_page_with_no_loader_that_is_not_kept_starts_over_when_the_user_changes(bool transitions)
    {
        var cut = Mount(transitions, "plain/1");
        await EventuallyAsync(() => Counts(cut), Has.Count.EqualTo(1));
        Increment(cut);
        await EventuallyAsync(() => Counts(cut), Is.EqualTo(new[] { "1:1" }));

        await SwitchUserAsync();

        await EventuallyAsync(() => Counts(cut), Is.EqualTo(new[] { "1:0" }));
    }

    [Test]
    public async Task A_named_slot_starts_over_when_the_user_changes()
    {
        var cut = Mount(transitions: false, "slotted/1", typeof(SideLayoutProbe));
        await EventuallyAsync(() => Counts(cut), Has.Count.EqualTo(1));
        Increment(cut);
        await EventuallyAsync(() => Counts(cut), Is.EqualTo(new[] { "1:1" }));

        await SwitchUserAsync();

        await EventuallyAsync(() => Counts(cut), Is.EqualTo(new[] { "1:0" }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task A_token_refresh_keeps_the_page(bool transitions)
    {
        var cut = Mount(transitions, "plain/1");
        await EventuallyAsync(() => Counts(cut), Has.Count.EqualTo(1));
        Increment(cut);
        await EventuallyAsync(() => Counts(cut), Is.EqualTo(new[] { "1:1" }));

        await ChangeUserAsync(Users.Authenticated(new Claim(ClaimTypes.Name, "alice"), new Claim("exp", "2000")));

        Assert.That(Counts(cut), Is.EqualTo(new[] { "1:1" }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Back_and_forward_after_a_user_change_keep_the_page(bool historyTraversal)
    {
        var cut = Mount(transitions: false, "plain/1");
        await EventuallyAsync(() => Counts(cut), Has.Count.EqualTo(1));
        await SwitchUserAsync();
        await EventuallyAsync(() => Counts(cut), Is.EqualTo(new[] { "1:0" }));
        Increment(cut);

        await _adapter.NavigateAsync("plain/2", intercepted: !historyTraversal, historyTraversal: historyTraversal);
        await _adapter.SettledAsync();

        await EventuallyAsync(() => Counts(cut), Is.EqualTo(new[] { "2:1" }));
    }
}
