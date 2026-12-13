using Bunit;
using ModRouter.Components;
using ModRouter.Core.Definitions;
using ModRouter.Core.Guards;
using ModRouter.Core.Loading;
using ModRouter.Navigation;
using Microsoft.Extensions.DependencyInjection;
using static ModRouter.Test.ComponentTestKit;

namespace ModRouter.Test;

/// <summary>The default error views never show a user the text of an exception: it can name servers, files and queries.</summary>
[TestFixture]
public sealed class ErrorTextTests
{
    const string Secret = "Server=db01;Password=hunter2";

    sealed class ThrowingLoader : IRouteLoader
    {
        public ValueTask<RouteLoadResult> LoadAsync(RouteLoadContext context) => throw new InvalidOperationException(Secret);
    }

    sealed class ThrowingGuard : IRouteGuard
    {
        public ValueTask<RouteGuardResult> CanActivateAsync(RouteGuardContext context) => throw new InvalidOperationException(Secret);
    }

    sealed class ThrowingStage : INavigationStage
    {
        public ValueTask<StageResult> RunAsync(RouteNavigationContext context) => throw new InvalidOperationException(Secret);
    }

    BunitContext _ctx = default!;

    [SetUp]
    public void SetUp() => _ctx = new BunitContext();

    [TearDown]
    public async Task TearDown() => await _ctx.DisposeAsync();

    [TestCase("loader")]
    [TestCase("guard")]
    [TestCase("stage")]
    public async Task The_default_route_error_view_hides_the_exception_text(string failing)
    {
        _ctx.Services.AddModRouter(map => map
            .Route("/loader", typeof(HomeProbe)).Loader<ThrowingLoader>()
            .Route("/guard", typeof(HomeProbe)).Guard<ThrowingGuard>()
            .Route("/stage", typeof(HomeProbe)));

        if (failing == "stage")
        {
            _ctx.Services.AddSingleton<INavigationStage, ThrowingStage>();
        }

        var adapter = new FakeNavigationAdapter("http://localhost/", "http://localhost/" + failing);
        _ctx.Services.AddSingleton<INavigationPlatformAdapter>(adapter);

        var cut = _ctx.Render<Components.ModRouter>(p => p.Add(r => r.DefaultLayout, typeof(MainLayoutProbe)));
        await EventuallyAsync(() => cut.Markup, Does.Contain("failed"));

        Assert.That(cut.Markup, Does.Not.Contain("hunter2"));
    }

    [Test]
    public async Task A_faulted_deferred_value_hides_the_exception_text_by_default()
    {
        var value = new DeferredValue<string>(Task.FromException<string>(new InvalidOperationException(Secret)));
        await EventuallyAsync(() => value.Status, Is.EqualTo(DeferredStatus.Faulted));

        var cut = _ctx.Render<ModDeferred<string>>(p => p.Add(c => c.Value, value));

        Assert.That(cut.Find("[data-mod-deferred-error]").TextContent, Is.EqualTo("This content could not be loaded."));
    }

    static async IAsyncEnumerable<string> Failing()
    {
        await Task.Yield();
        yield return "first";

        throw new InvalidOperationException(Secret);
    }

    [Test]
    public async Task A_faulted_stream_hides_the_exception_text_by_default()
    {
        var stream = new RouteStream<string>(Failing());
        ((IRouteStream)stream).Start(CancellationToken.None);
        await EventuallyAsync(() => stream.Error, Is.Not.Null);

        var cut = _ctx.Render<ModStream<string>>(p => p.Add(c => c.Value, stream));

        Assert.That(cut.Find("[data-mod-stream-error]").TextContent, Is.EqualTo("This content could not be loaded."));
    }
}
