# Samples Phase 1: Move and Rename Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Create `samples/` with the CRM in it, rename the old sample to the browser-test app it is, and start the Samples guide page.

**Architecture:** Moves with `git mv` plus path updates, no behavior change. Three docs tests keep the new paths honest: sample snippets, links into the repository, and the samples page listing every sample.

**Tech Stack:** .NET 11, Blazor WebAssembly, NUnit, DocFX, GitHub Actions, Node 22 + Chrome for the browser checks.

**Spec:** `docs/superpowers/specs/2026-12-07-samples-reorganization-design.md`. This plan is its phase 1. Phases 2 to 6 get their own plans.

## Global Constraints

- No change to the library projects.
- `ModRouter.Sample` becomes `ModRouter.BrowserTests`; `ModRouter.Sample.Extra` becomes `ModRouter.BrowserTests.Extra`. Both stay at the repository root. "Their behavior and checks do not change."
- The CRM moves to `samples/Crm`, keeps its assembly name `ModRouter.Crm`, its look and its guide, and targets `net11.0`.
- The CRM stays published at `https://modrouter.github.io/blazor-modrouter/crm/`.
- Sample README sections, in order: `## What it shows`, `## Run it`, `## Read these files first`, `## Docs`.
- Links from docs pages to repository folders are absolute: `https://github.com/modrouter/blazor-modrouter/tree/main/<folder>` or `.../blob/main/<file>`.
- `ModRouter/CHANGELOG.md` and `docs/superpowers/` are history: do not rewrite old paths there.
- Commit messages carry no `Co-Authored-By: Claude` trailer.
- Branch: `samples-reorganization`.
- Use `sed -b -i` for bulk edits so line endings are kept.

## Review Focus

- A lesson or docs page still naming an old folder would pass the snippet test unchecked: a reader expects every path to exist (Task 3 test).
- The renamed `TrimmerRootAssembly` not matching the new assembly name trims the Extra pages away silently: the trimmed publish must still find them (Task 1, step 5).
- A deep link into the published CRM after the move and the framework bump must still open that screen (Task 2, step 7).
- A contributor with old `bin/`, `obj/` or `node_modules/` left behind: no empty old folders should remain (Tasks 1 and 2).
- Linux CI is case-sensitive: `samples/Crm` must be spelled the same in tests, docs and workflows (tests use exact paths).

---

### Task 1: Rename the sample to the browser-test app

**Files:**
- Move: `ModRouter.Sample/` → `ModRouter.BrowserTests/`; inside it `ModRouter.Sample.csproj` and `.slnx` → `ModRouter.BrowserTests.*`
- Move: `ModRouter.Sample.Extra/` → `ModRouter.BrowserTests.Extra/`, csproj renamed to match
- Modify: `ModRouter.Test/ModRouter.Test.csproj`, `ModRouter.Test/CompatibilityRouterTests.cs`, `.github/workflows/ci.yml`, `docs-site/docfx.json`, `ModRouter/README.md`, `ModRouter/docs/development.md`, `ModRouter/docs/routing.md`, `ModRouter/docs/route-sources.md`, `ModRouter/docs/devtools.md`, `README.md`, `CLAUDE.md`

**Interfaces:**
- Produces: namespaces `ModRouter.BrowserTests` and `ModRouter.BrowserTests.Extra`; `ModRouter.BrowserTests/tools/{serve,verify-all}.mjs`.

- [ ] **Step 1: Move**

```bash
git mv ModRouter.Sample ModRouter.BrowserTests
git mv ModRouter.Sample.Extra ModRouter.BrowserTests.Extra
git mv ModRouter.BrowserTests/ModRouter.Sample.csproj ModRouter.BrowserTests/ModRouter.BrowserTests.csproj
git mv ModRouter.BrowserTests/ModRouter.Sample.slnx ModRouter.BrowserTests/ModRouter.BrowserTests.slnx
git mv ModRouter.BrowserTests.Extra/ModRouter.Sample.Extra.csproj ModRouter.BrowserTests.Extra/ModRouter.BrowserTests.Extra.csproj
rm -rf ModRouter.BrowserTests/bin ModRouter.BrowserTests/obj ModRouter.BrowserTests.Extra/bin ModRouter.BrowserTests.Extra/obj
```

- [ ] **Step 2: Replace the name**

```bash
git grep -l 'ModRouter\.Sample' -- ModRouter.BrowserTests ModRouter.BrowserTests.Extra ModRouter.Test .github CLAUDE.md README.md ModRouter/README.md ModRouter/docs | xargs sed -b -i 's/ModRouter\.Sample/ModRouter.BrowserTests/g'
```

This covers namespaces, project references, `TrimmerRootAssembly`, `launchSettings.json` and the `.styles.css` link in `wwwroot/index.html`. Page titles ("Router sample") and type names (`SampleSession`) stay: the checks assert on them.

- [ ] **Step 3: Reword where the docs call it a sample**
  - `ModRouter.BrowserTests/README.md`: open with "The browser-test app for ModRouter: a standalone Blazor WebAssembly app that the checks in `tools/` drive. It is not a sample to learn from; for those see the [samples](../samples/README.md)." Delete the `## Results` section.
  - `development.md`: heading `## The browser-test app, the browser checks and the benchmarks`; "the sample" → "the browser-test app"; its README link becomes `https://github.com/modrouter/blazor-modrouter/blob/main/ModRouter.BrowserTests/README.md`. Check for links to the old heading anchor.
  - `routing.md`, `route-sources.md`, `devtools.md`, `ModRouter/README.md` (the Development row and the run command's paragraph), `CLAUDE.md`, `ci.yml` step names and messages: same wording.
  - `README.md` layout row: "The browser-test app, and the class library whose pages it finds by reflection".
  - `docs-site/docfx.json`: delete the `"ModRouter.Sample/README.md"` entry.

- [ ] **Step 4: Tests pass**

Run: `dotnet test ModRouter.Test -f net10.0`
Expected: all pass.

- [ ] **Step 5: Browser checks pass on a trimmed publish**

```bash
dotnet publish ModRouter.BrowserTests/ModRouter.BrowserTests.csproj -c Release -o "$SCRATCH/pub"
node ModRouter.BrowserTests/tools/serve.mjs "$SCRATCH/pub/wwwroot" 5177   # run in the background
node ModRouter.BrowserTests/tools/verify-all.mjs http://localhost:5177/
```

`$SCRATCH` is a temporary folder outside the repository. Expected: every check passes, including `/extra/3` in the pages mode. Stop the server.

- [ ] **Step 6: Commit** — `git commit -am "Rename the sample to ModRouter.BrowserTests"` (the moves are already staged)

---

### Task 2: Move the CRM to `samples/Crm`

**Files:**
- Move: `ModRouter.Crm/` → `samples/Crm/`
- Create: `samples/Samples.slnx`, `samples/README.md`, `ModRouter.Test/SampleSnippetTests.cs`
- Delete: `samples/Crm/ModRouter.Crm.slnx`, `ModRouter.Test/CrmSnippetTests.cs`
- Modify: `samples/Crm/ModRouter.Crm.csproj`, `samples/Crm/README.md`, `ModRouter/docs/lessons.md`, `ModRouter/docs/lessons/*.md`, `ModRouter/docs/organizing-routes.md`, `.github/workflows/ci.yml`, `.github/workflows/docs.yml`, `CLAUDE.md`, `PRODUCT.md`, `README.md`

**Interfaces:**
- Produces: `SampleSnippetTests.Root` is not needed by others; the repository root is `Path.GetFullPath(Path.Combine(RouterDocs.Root, ".."))`. `samples/Samples.slnx` is the solution later phases add to.

- [ ] **Step 1: Write `SampleSnippetTests`, replacing `CrmSnippetTests`**

Keep the old fence parser (comment styles `//`, `@*`, `/*`; ellipsis lines skipped). Differences:
- the path pattern is `(?<![\w./-])samples/(?<path>[^\s*]+)`, resolved from the repository root;
- `Pages()` yields `README.md` and every `docs/**/*.md`; `Lessons()` yields `docs/lessons/*.md`.

```csharp
[TestCaseSource(nameof(Pages))]
public void The_code_a_page_quotes_from_a_sample_exists_in_it(string page)
// Assert.That(problems, Is.Empty): "block N: <file> does not exist" / "block N (<file>): not in the file: <line>"

[TestCaseSource(nameof(Lessons))]
public void Every_lesson_quotes_sample_code(string lesson)
// Assert.That(Snippets(...).Count(), Is.GreaterThan(0))
```

- [ ] **Step 2: Run it, expect failure**

Run: `dotnet test ModRouter.Test -f net10.0 --filter "FullyQualifiedName~SampleSnippetTests"`
Expected: `Every_lesson_quotes_sample_code` fails for all ten lessons.

- [ ] **Step 3: Move and update paths**

```bash
mkdir -p samples
git mv ModRouter.Crm samples/Crm
git rm samples/Crm/ModRouter.Crm.slnx
rm -rf samples/Crm/bin samples/Crm/obj
git grep -l 'ModRouter\.Crm/' -- ModRouter/docs CLAUDE.md PRODUCT.md .github | xargs sed -b -i 's#ModRouter\.Crm/#samples/Crm/#g'
```

Then by hand:
- `docs.yml`: both path filters are `samples/Crm/**`; the publish line is `samples/Crm/ModRouter.Crm.csproj`.
- Commands: `dotnet run --project samples/Crm --urls http://localhost:5401` in `lessons.md`, `CLAUDE.md` and the CRM README. `CLAUDE.md`: "`npm run css` in `samples/Crm`", and the snippet rule names `SampleSnippetTests` and applies to any docs page.
- `PRODUCT.md`: `SampleSnippetTests`.
- `README.md` layout table: replace the CRM row with `| [`samples`](samples) | Sample apps, starting with the guided CRM, [live online](https://modrouter.github.io/blazor-modrouter/crm/) |`.

- [ ] **Step 4: Retarget and wire up**
- `ModRouter.Crm.csproj`: `<TargetFramework>net11.0</TargetFramework>`, both `Microsoft.AspNetCore.Components.WebAssembly*` packages `11.0.0`, project references `..\..\ModRouter\...` and `..\..\ModRouter.DevTools\...`.
- `samples/Samples.slnx`: `Crm/ModRouter.Crm.csproj`, plus a `/Libraries/` folder with `../ModRouter/ModRouter.csproj` and `../ModRouter.DevTools/ModRouter.DevTools.csproj`.
- `ci.yml`: in the net11.0 build step, replace the CRM line with `dotnet build samples/Samples.slnx -c Release`.

- [ ] **Step 5: READMEs**
- `samples/Crm/README.md`: heading `# Sample CRM`, then the four sections. Redistribute the existing text; "Read these files first" lists `Program.cs`, `Crm/CrmRoutes.cs`, `Crm/Routing/RoutingClasses.cs`; "Docs" links `../../ModRouter/docs/lessons.md`.
- `samples/README.md`: `# Samples`, how to run (`dotnet run --project samples/<folder>`), and a link to `../ModRouter/docs/samples.md` (created in Task 3). No table here: the guide page holds the only one.

- [ ] **Step 6: Tests and builds pass**

Run: `dotnet build samples/Samples.slnx -c Release` (0 errors), then `dotnet test ModRouter.Test -f net10.0` (all pass).

- [ ] **Step 7: The published CRM still deep-links**

```bash
dotnet publish samples/Crm/ModRouter.Crm.csproj -c Release -o "$SCRATCH/crm"
node ModRouter.BrowserTests/tools/serve.mjs "$SCRATCH/crm/wwwroot" 5178   # run in the background
```

In a browser open `http://localhost:5178/`, then reload on an account's page. Expected: styled, the guide and route log work, the reload shows the same account, and the console has no errors. Stop the server. `git status` shows no change to `wwwroot/css/output.css` beyond the move; if Node rebuilt it, keep the rebuilt file only if it differs because of the markup.

- [ ] **Step 8: Commit** — `git add -A samples ModRouter.Test && git commit -am "Move the sample CRM to samples/Crm on net11.0"`

---

### Task 3: The Samples guide page and its checks

**Files:**
- Create: `ModRouter/docs/samples.md`, `ModRouter.Test/SampleConsistencyTests.cs`
- Modify: `ModRouter.Test/DocumentationLinkTests.cs`, `ModRouter/README.md`, `docs-site/ModRouter/toc.yml`, `docs-site/index.md`, `README.md`

**Interfaces:**
- Consumes: `samples/Crm/README.md` from Task 2; `RouterDocs.Root`.
- Produces: `SampleConsistencyTests` (phase 2 adds the README-section and `Samples.slnx` checks to it).

- [ ] **Step 1: Write the failing tests**

```csharp
// SampleConsistencyTests.cs: a sample is any folder below samples/ that has a README.md, skipping bin, obj and node_modules.
[Test]
public void The_samples_page_links_every_sample()
// for each such folder, as a '/'-separated path from the repository root:
// Assert.That(RouterDocs.Read("docs/samples.md"), Does.Contain($"https://github.com/modrouter/blazor-modrouter/tree/main/{folder})"));
// and Assert.That(count, Is.GreaterThan(0))

// DocumentationLinkTests.cs
[TestCaseSource(nameof(Files))]
public void Every_link_into_the_repository_names_something_that_exists(string file)
// links matching ^https://github\.com/modrouter/blazor-modrouter/(blob|tree)/main/(?<path>[^#?]+):
// File.Exists or Directory.Exists under the repository root, else report the link

[TestCaseSource(nameof(Files))]
public void No_page_names_a_folder_that_moved(string file)
// Assert.That(RouterDocs.Read(file), Does.Not.Match(@"ModRouter\.Sample(?!s)|ModRouter\.Crm/|--project ModRouter\.Crm"));
```

- [ ] **Step 2: Run them, expect failure**

Run: `dotnet test ModRouter.Test -f net10.0 --filter "FullyQualifiedName~SampleConsistencyTests|FullyQualifiedName~DocumentationLinkTests"`
Expected: `The_samples_page_links_every_sample` fails (no `docs/samples.md`).

- [ ] **Step 3: Write `ModRouter/docs/samples.md`**

`# Samples`, one sentence saying they are in the repository's `samples/` folder, a back link to the README, how to clone, and one table:

| I want to see | Sample | Run it |
|---|---|---|
| The router's features one at a time, with a guide | `[Sample CRM](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Crm)` ([live](https://modrouter.github.io/blazor-modrouter/crm/)) | `dotnet run --project samples/Crm` |

- [ ] **Step 4: Link the page**
- `ModRouter/README.md` documentation table: `| [Samples](docs/samples.md) | Which sample app shows what, and how to run it |`, after Guided lessons.
- `docs-site/ModRouter/toc.yml`: `Samples` after the Guided lessons entry.
- `docs-site/index.md`: `- [Samples](../ModRouter/docs/samples.md): apps to run and read`.
- `README.md`: the samples row links the page.

No "See it running" links yet: each later phase adds them with its sample.

- [ ] **Step 5: Everything passes**

```bash
dotnet test ModRouter.Test
dotnet tool restore
dotnet docfx docs-site/docfx.json
```

Expected: all tests pass on net8.0 to net11.0; docfx reports no new broken-link warnings against `main`'s.

- [ ] **Step 6: Commit** — `git add -A ModRouter ModRouter.Test docs-site && git commit -am "Add the Samples guide page"`
