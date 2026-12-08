# Development

Running the tests, the browser-test app, its browser checks and the benchmarks. Back to the [README](../README.md).

## Tests

```bash
dotnet test ModRouter.Test
```

What the main test classes check:

| Test class | What it checks |
|---|---|
| `DifferentialTests` | the trie against an independent brute-force evaluator, on random route tables |
| `RoundTripTests` | `GenerateUrl` against `Match` |
| `UrlGenerationFallbackTests` | the template fallback never changes a canonical generation |
| `PageDiscoveryTests` | discovery, using a fixture namespace of page components (`DiscoveryFixtures.cs`, one sub-namespace per mistake) |
| `MarkupRoutesTests` | `ModRouter` mounted with `<Routes>` in bUnit |
| `ArchitectureTests` | `Core/` is Blazor-free, `Discovery/` is the only code that enumerates assembly types, the authorization packages stay inside `Authorization/` and `Compatibility/`, and the public surface is the listed one |
| `AuthorizationDifferentialTests` | the guard against the built-in `AuthorizeRouteView`, cell by cell |
| `BuiltInConstraintParityTests` | the constraints against the built-in router's |
| `CompatibilityRouterTests` | a typical-site-shaped `App` over the compatibility layer (its pages live in `ModRouter.Test.Fixtures`, an assembly whose every page is valid) |
| `CompatibilityMatrixTests` | reads the [compatibility matrix](compatibility.md#compatibility-matrix) and checks that every *supported* row names a test that exists |
| `RouterLogTests` | each log event's id, name, level and placeholders, and the [Log events](observability.md#log-events) table against the code |
| `TelemetryTests` | the activities and records of every kind of navigation |
| `RouterDiagnosticsTests` | the history |
| `OutletWarningTests` | the outlet warning's probe table, in both render modes |
| `ExplainAdditionsTests` | the structured `Explain` candidates and `TryGetRouteUrl` |

In a real browser, the browser-test app's `tools/verify-modes.mjs` checks the pages and markup modes, and `tools/verify-compat.mjs` the compat mode.

The whole suite also runs in two telemetry modes, which must pass like the plain run (a few tests about one mode only are
reported as inconclusive in the other):

```bash
MODROUTER_TEST_TELEMETRY=listener dotnet test ModRouter.Test   # an ActivityListener samples every router activity
MODROUTER_TEST_TELEMETRY=history dotnet test ModRouter.Test    # every coordinator keeps a history of 50
```

In the listener mode the run fails (`TearDown failed for test fixture ... TelemetryModeSetup`, exit code 1) when an activity the
suite started was never stopped.

## The browser-test app, the browser checks and the benchmarks

`ModRouter.BrowserTests` is a standalone Blazor WebAssembly app that exercises every feature in a real browser (it is not deployed). Run it, and see its pages, modes and checks, in its [README](https://github.com/modrouter/blazor-modrouter/blob/main/ModRouter.BrowserTests/README.md):

```bash
dotnet run --project ModRouter.BrowserTests --urls http://localhost:5199
```

bUnit cannot reproduce Blazor's navigation hooks, so Node scripts in the app's `tools/` folder (Node 22+ and Chrome) check the running app. Each takes the URL of the running app, and `verify-all.mjs` runs them in turn and fails if any does:

```bash
node ModRouter.BrowserTests/tools/verify-all.mjs http://localhost:5199/            # all of the following, one after the other
node ModRouter.BrowserTests/tools/verify.mjs http://localhost:5199/                # navigation, guards, loaders, links, title, focus and scroll
node ModRouter.BrowserTests/tools/verify-modes.mjs http://localhost:5199/ all     # the pages and markup modes (or: markup | pages)
node ModRouter.BrowserTests/tools/verify-compat.mjs http://localhost:5199/        # the compatibility layer
node ModRouter.BrowserTests/tools/verify-transitions.mjs http://localhost:5199/   # per-route view transitions
node ModRouter.BrowserTests/tools/test-transitions.mjs                            # the arithmetic of live transitions; needs no app
```

The continuous integration runs them too, in the `browser` job: it publishes the app trimmed in Release, serves the publish with `tools/serve.mjs` (as a published app is served) and runs `verify-all.mjs` in headless Chrome, so a regression in focus, scroll, view transitions or the trimmed build fails the build. Set `CHROME_PATH` when Chrome is not at its default location.

The benchmarks (`ModRouter.Benchmarks`, BenchmarkDotNet) measure matching, generation, `Explain` and compilation through the public API over synthetic tables of 10 to 10,000 routes. Run one class at a time, in Release:

```bash
dotnet run -c Release --project ModRouter.Benchmarks -- --filter "*MatchBenchmarks*" --job short
```

The other classes are `GenerationBenchmarks`, `ExplainBenchmarks` and `CompileBenchmarks`. The figures and how to read them are on the [performance](performance.md) page; `MatchAllocationTests` in the test project enforces a per-match allocation budget on every `dotnet test` run.
