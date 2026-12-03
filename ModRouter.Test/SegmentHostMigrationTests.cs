using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using ModRouter.Core.Definitions;
using ModRouter.Core.Loading;
using ModRouter.Navigation;

namespace ModRouter.Test;

/// <summary>The "Migrating a page that parses its own sub-URL" recipe, run as written.</summary>
[TestFixture]
public sealed class SegmentHostMigrationTests
{
    public sealed class OrdersLoader : IRouteLoader
    {
        public static int Calls;

        public ValueTask<RouteLoadResult> LoadAsync(RouteLoadContext context)
            => ValueTask.FromResult(RouteLoadResult.Create(Interlocked.Increment(ref Calls)));
    }

    /// <summary>The list page; the adapter renders where its outlet is.</summary>
    public sealed class OrdersPage : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "section");
            builder.OpenComponent<ModRouter.Components.ModRouterOutlet>(1);
            builder.CloseComponent();
            builder.CloseElement();
        }
    }

    /// <summary>The adapter: gives the legacy tree its segments, a close callback and an updated callback.</summary>
    public sealed class OrdersHost : ComponentBase
    {
        public static OrdersHost? Instance;

        [Parameter]
        public string? ChildRoute { get; set; }

        [Inject]
        INavigationService Navigation { get; set; } = default!;

        public string[] Segments => (ChildRoute ?? string.Empty).Split('/', StringSplitOptions.RemoveEmptyEntries);

        public Task CloseAsync() => Navigation.NavigateToParentAsync();

        public Task ChildUpdatedAsync() => Navigation.RevalidateAsync("orders");

        protected override void OnInitialized() => Instance = this;

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, string.Join("|", Segments));
    }

    static void Routes(RouteMap map) => map
        .Route("/", typeof(ShowProbe), name: "home")
        .Route("/orders", typeof(OrdersPage), name: "orders", children: orders => orders
            .Index(typeof(ShowProbe), name: "orders-index")
            .Route("{*ChildRoute}", typeof(OrdersHost), name: "orders-host", title: "Orders"))
        .Loader<OrdersLoader>();

    BunitContext _ctx = default!;
    IDisposable _lease = default!;

    INavigationService Navigation => _ctx.Services.GetRequiredService<INavigationService>();

    [SetUp]
    public async Task SetUp()
    {
        OrdersLoader.Calls = 0;
        OrdersHost.Instance = null;
        _ctx = new BunitContext();
        _ctx.Services.AddModRouter(Routes);
        _ctx.Services.AddSingleton<INavigationPlatformAdapter>(new FakeNavigationAdapter("http://localhost/", "http://localhost/") { ExecuteNavigateTo = true });
        var coordinator = _ctx.Services.GetRequiredService<NavigationCoordinator>();
        _lease = coordinator.Attach();
        await coordinator.NavigateInitialAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        _lease?.Dispose();
        await _ctx.DisposeAsync();
    }

    [Test]
    public async Task The_adapter_gets_the_segments_closes_to_the_list_with_its_query_and_a_child_update_reloads_only_the_list()
    {
        await Navigation.NavigateToAsync("orders/5/case/7?inactive=true");

        Assert.That(Navigation.Current!.Chain!.Leaf.RouteName, Is.EqualTo("orders-host"));
        Assert.That(Navigation.Current.Chain.Leaf.InheritedParameters.Get<string>("ChildRoute"), Is.EqualTo("5/case/7"));
        Assert.That(Navigation.Current.Title, Is.EqualTo("Orders"));
        Assert.That(OrdersLoader.Calls, Is.EqualTo(1));

        var result = await Navigation.RevalidateAsync("orders");

        Assert.That(result.Succeeded, Is.True);
        Assert.That(OrdersLoader.Calls, Is.EqualTo(2));
        Assert.That(Navigation.Current!.Path, Is.EqualTo("/orders/5/case/7"), "the hosted tree stays where it was");

        await Navigation.NavigateToParentAsync();

        Assert.That(Navigation.Current!.Path, Is.EqualTo("/orders"));
        Assert.That(Navigation.Current.Query, Is.EqualTo("?inactive=true"));
        Assert.That(Navigation.Current.Chain!.Leaf.RouteName, Is.EqualTo("orders-index"));
    }

    [Test]
    public async Task A_deep_link_is_built_from_the_route_name()
    {
        var url = Navigation.GetRouteUrl("orders-host", new Dictionary<string, object?> { ["ChildRoute"] = "5/case/7" });

        Assert.That(url, Is.EqualTo("/orders/5/case/7"));
        await Navigation.NavigateToRouteAsync("orders-host", new { ChildRoute = "5/case/7" }, new { tab = "notes" });
        Assert.That(Navigation.Current!.Path + Navigation.Current.Query, Is.EqualTo("/orders/5/case/7?tab=notes"));
    }
}
