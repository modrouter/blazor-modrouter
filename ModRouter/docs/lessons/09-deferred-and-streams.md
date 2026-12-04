# Lesson 9: Deferred values and streams

Show the page at once and let the slow parts fill in: a deferred value arrives once, a stream keeps arriving. Back to the [guided lessons](../lessons.md).

**Live demo:** the [sample CRM](https://modrouter.github.io/blazor-modrouter/crm/), chapter 9, Deferred and streams

## See it

1. Open the **dashboard**. The page is on screen at once: the accounts and the **Accounts** count are already there.
2. The three figures at the top are not. Each shows a grey skeleton and then its own value, one after the other: they were separate promises.
3. The **Forecast** card fails: *Not loaded · Try again*. The other cards are fine, and so is the page. Click **Try again** and the forecast arrives.
4. Watch **Live activity**. Lines arrive one at a time, newest on top, with *Listening for more* above them until the feed ends.
5. Slow the network down with the control in the guide and click **Replay loading**. The figures take longer, and the page never waits for them.
6. Open **Accounts**, then come back. The feed starts over: it stopped when you left, and the router started a new one when the dashboard came back.

## Read it

[Lesson 6](06-loaders.md) split a loader's answer in two: what the page needs to appear, and what it can wait for. This lesson uses both halves on one page.

### The loader returns the page and promises the rest

```csharp
// ModRouter.Crm/Crm/Routing/RoutingClasses.cs
public sealed class DashboardLoader(Network network) : IRouteLoader
return ValueTask.FromResult(RouteLoadResult.Create(view)
.Defer("forecast", FigureAsync(3, Forecast, lifetime))
.Stream("live", LiveAsync(lifetime)));
```

`Create(view)` is the critical data. The navigation waits for it, and here it is instant, so the dashboard shows at once. Everything after it is a promise:

| Call | What it promises | What the page gets |
|---|---|---|
| `.Defer("name", task)` | One value, later | A `DeferredValue<T>`: pending, then succeeded or faulted |
| `.Stream("name", asyncEnumerable)` | Many values, over time | A `RouteStream<T>`: a list that grows, then completes or faults |

Neither one holds the navigation up, and a failure in either stays in its own slot: it never fails the navigation. A result that carries a deferred value or a stream is never cached, so a page that uses `CacheFor` keeps its plain data in a separate loader, as lesson 6 showed.

The loader is on the dashboard's route:

```csharp
// ModRouter.Crm/Crm/CrmRoutes.cs
.Loader<DashboardLoader>()
```

### A deferred value is a task the router watches

Each figure is an ordinary task. The pretend network makes each hop take time, so the figures with more hops arrive later:

```csharp
// ModRouter.Crm/Crm/Routing/RoutingClasses.cs
await network.WaitAsync(lifetime);
```

Pass `context.LifetimeToken` (here `lifetime`) to the work. It is canceled when the level is discarded, so a visitor who leaves does not leave requests running.

The forecast throws on its first call so the error view has something to show:

```csharp
// ModRouter.Crm/Crm/Routing/RoutingClasses.cs
? throw new InvalidOperationException("The forecast service is warming up.")
```

### Reading a deferred value

A card names the slot it wants and says what to show in each state:

```razor
@* ModRouter.Crm/Crm/Pages/DashboardPage.razor *@
<ModDeferred T="string" Name="forecast">
<ChildContent Context="value">@value</ChildContent>
</ModDeferred>
```

`Fallback` shows until the value arrives, `ChildContent` when it succeeds, and `Error` when it faults. Without an `Error` fragment the component renders the exception's message in a `role="alert"` element. `Name` finds the slot in the route data the page was given. A name the current route does not provide shows the fallback and never throws, because while a navigation replaces a page Blazor can hand the old page the next page's data for a moment.

### A stream starts when the page commits

```csharp
// ModRouter.Crm/Crm/Routing/RoutingClasses.cs
async IAsyncEnumerable<LiveEvent> LiveAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
await Task.Delay(Math.Max(500, network.LatencyMs + 300), cancellationToken);
yield return new LiveEvent(Script[i].Kind, account.Id, account.Name, Script[i].Verb);
```

The source is an `IAsyncEnumerable<T>`. The router does not enumerate it while the navigation is only being prepared, so a navigation a guard turns away starts nothing. It starts when the navigation **commits**, and cancels it when the level is discarded: that is why the feed starts over when you come back, and why nothing keeps running while you are on another page.

```razor
@* ModRouter.Crm/Crm/Pages/DashboardPage.razor *@
<ModStream T="LiveEvent" Name="live">
<ItemTemplate Context="item">
</ModStream>
```

`ItemTemplate` renders each item, `Fallback` shows before the first one, `InProgress` shows after the last item while the stream is still open, and `Error` shows if the source throws. The dashboard puts the items in a column that is reversed with CSS, so the newest line is on top and *Listening for more* sits above it.

### Starting over

```csharp
// ModRouter.Crm/Crm/Pages/DashboardPage.razor.cs
Task Replay() => Navigation.ReloadAsync();
```

`ReloadAsync` runs the loaders of the page on screen again. The page stays where it is, the figures go back to their skeletons, and a new stream starts. A deferred value that failed is retried the same way.

### Deferred, or a stream, or neither

- Plain critical data when the page makes no sense without it, or when you want `CacheFor`.
- A deferred value when one answer is slow and the page is useful without it.
- A stream when answers keep coming and the page should show them as they do.

## Your turn

1. Make the forecast succeed the first time: remove the throw from `Forecast` in `RoutingClasses.cs`, and watch the card fill in with the others.
2. Make the live feed stop after four events. What does `InProgress` show afterwards, and why?
3. Turn the **Accounts** count into a deferred value too. Which of the page's first-paint guarantees did you give up?
4. Slow the network to its maximum and leave the dashboard before the forecast arrives. What does the route log show, and what happened to the request?

## What you learned

- A loader can return the page at once and promise the rest with `Defer` (one value) and `Stream` (many).
- Each promise has its own state and its own error, and none of them fails the navigation.
- Pass the lifetime token to deferred work and stream sources: it is canceled when the visitor leaves.
- A stream starts when the navigation commits and stops when the level is discarded.
- A result with a deferred value or a stream is never cached.

Next: [Lesson 10, The route log](10-the-route-log.md).
