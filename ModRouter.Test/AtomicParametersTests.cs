using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using ModRouter.Components;
using ModRouter.Core.Definitions;
using ModRouter.Core.Loading;
using ModRouter.Navigation;

namespace ModRouter.Test;

/// <summary>What a pane sees when it switches records: the route value and the data loaded for it.</summary>
[TestFixture]
public sealed class AtomicParametersTests
{
    public sealed record Customer(int Id);

    public sealed class CustomerLoader : IRouteLoader
    {
        public ValueTask<RouteLoadResult> LoadAsync(RouteLoadContext context)
            => ValueTask.FromResult(RouteLoadResult.Create(new Customer(Convert.ToInt32(context.Parameters.Values["customerId"], System.Globalization.CultureInfo.InvariantCulture))));
    }

    public sealed class RecordingPage : ComponentBase
    {
        public static readonly List<(int Parameter, int? Data, int? LoadedFor)> Snapshots = [];

        public static readonly List<(int Parameter, int? Data, int? LoadedFor)> FirstPasses = [];

        bool _seen;

        [Parameter]
        public int CustomerId { get; set; }

        [CascadingParameter]
        ModRouteData Data { get; set; } = ModRouteData.Empty;

        protected override void OnParametersSet()
        {
            var snapshot = (CustomerId, Data.Get<Customer>()?.Id, Data.Parameters.TryGet<int>("customerId", out var loadedFor) ? loadedFor : (int?)null);
            Snapshots.Add(snapshot);

            if (!_seen)
            {
                _seen = true;
                FirstPasses.Add(snapshot);
            }
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, $"{CustomerId}");
    }

    BunitContext _ctx = default!;

    [SetUp]
    public void SetUp()
    {
        RecordingPage.Snapshots.Clear();
        RecordingPage.FirstPasses.Clear();
        _ctx = new BunitContext();
    }

    [TearDown]
    public async Task TearDown() => await _ctx.DisposeAsync();

    [Test]
    public async Task Data_Parameters_names_the_record_the_data_was_loaded_for_so_a_mixed_pass_can_be_told_apart()
    {
        _ctx.Services.AddModRouter(map => map.Route("/customers/{CustomerId:int}", typeof(RecordingPage), name: "customer").Loader<CustomerLoader>());
        _ctx.Services.AddSingleton<INavigationPlatformAdapter>(new FakeNavigationAdapter("http://localhost/", "http://localhost/customers/1") { ExecuteNavigateTo = true });
        var cut = _ctx.Render<Components.ModRouter>();
        var navigation = _ctx.Services.GetRequiredService<INavigationService>();

        await _ctx.Renderer.Dispatcher.InvokeAsync(() => navigation.NavigateToAsync("customers/2"));
        await _ctx.Renderer.Dispatcher.InvokeAsync(() => navigation.NavigateToAsync("customers/1"));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("1")));

        // Blazor delivers a cascading value and the explicit parameters in separate passes, so a pass can pair the new id with the
        // previous record's data (or the reverse). Data.Parameters is what lets the page tell: it always names the record the data is for.
        Assert.That(RecordingPage.Snapshots.All(s => s.LoadedFor == s.Data), Is.True, "Data.Parameters names the record the data is for");
        Assert.That(RecordingPage.Snapshots.Where(s => s.LoadedFor == s.Parameter).Select(s => s.Parameter), Does.Contain(2), "the consistent passes include each record");
        Assert.That(RecordingPage.Snapshots.Last(), Is.EqualTo((1, 1, 1)), "the page ends on the record on screen with its own data");
    }

    [Test]
    public async Task A_route_that_recreates_its_component_per_value_starts_every_instance_with_its_own_record()
    {
        _ctx.Services.AddModRouter(map => map.Route("/customers/{CustomerId:int}", typeof(RecordingPage), name: "customer", reuse: RouteComponentReuse.RecreateWhenParametersChange).Loader<CustomerLoader>());
        _ctx.Services.AddSingleton<INavigationPlatformAdapter>(new FakeNavigationAdapter("http://localhost/", "http://localhost/customers/1") { ExecuteNavigateTo = true });
        var cut = _ctx.Render<Components.ModRouter>();
        var navigation = _ctx.Services.GetRequiredService<INavigationService>();

        await _ctx.Renderer.Dispatcher.InvokeAsync(() => navigation.NavigateToAsync("customers/2"));
        await _ctx.Renderer.Dispatcher.InvokeAsync(() => navigation.NavigateToAsync("customers/1"));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("1")));

        NUnit.Framework.TestContext.Out.WriteLine(string.Join("\n", RecordingPage.Snapshots));

        // The instance being replaced can still be handed the new data for one pass before it is disposed; every instance that is created starts consistent.
        Assert.That(RecordingPage.FirstPasses, Has.Count.EqualTo(3));
        Assert.That(RecordingPage.FirstPasses.All(s => s.LoadedFor == s.Parameter && s.Data == s.Parameter), Is.True, "each new instance starts with its own record");
    }
}
