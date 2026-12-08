# Versioning and releases

How ModRouter is versioned, what a breaking change is, and how a release is cut. Back to the [README](../README.md).

## Packages and version

`ModRouter` and `ModRouter.Server` are released together under one version (`Version` in `ModRouter.Package.props`). The typed-route source
generator ships inside the `ModRouter` package.

The version follows [Semantic Versioning 2.0.0](https://semver.org).

- Until 1.0.0 the line is a preview. A minor version may break the public API (the changelog says so under "Changed" or "Removed"). A patch version only fixes.
- From 1.0.0 a breaking change needs a major version.
- Pre-releases use `-preview.N`, then `-rc.N`, then the stable version.

## What is the public API

- **Types and members.** Every public type is pinned by `ArchitectureTests`. The test fails when a type becomes public or stops being public until `ReviewedPublicTypes` is edited on purpose, so each addition or removal is a reviewed decision.
  - A breaking change is removing or renaming a public member, changing its signature, or changing what it does in a way the [compatibility matrix](compatibility.md) or the documentation promises.
  - Internal types are not API (`InternalsVisibleTo` is for the test project only).
- **Diagnostics.** The `RT####` and `MRG###` codes are stable and never reused for another problem; their message text is not API. Log event ids and the
  `ActivitySource` name in [Observability](observability.md) are stable; adding an event is not breaking.
- **Browser contract.** The asset path `_content/ModRouter/mod-router.js`, the `data-mod-*` attributes the router renders (`data-mod-router-announcer`,
  `data-mod-route-error-host`, `data-mod-keep-alive`) and the CSS class `mod-route-link-active` are stable. The exported functions of `mod-router.js` are not API.
  - For [live transitions](transitions.md), these are stable too: the asset path `_content/ModRouter/mod-router-transitions.js`
    and its `registerTransition` function, the `data-mr-no-swipe` attribute, the `mr:transition` event, and the classes
    `mr-fill`, `mr-transition-host` and `mr-page`. The module's other exports are not API.
- **Behavior defaults.** Changing a default option value (focus, scroll, announcements, cache sizes) is a breaking change after 1.0.

## Deprecation

1. A member or type is first marked `[Obsolete]` with a message that names the replacement (and a diagnostic id for a type that has call sites to find).
2. It keeps working for at least one minor version.
3. It is removed in the next major (in a preview line, the next minor).

The changelog lists it under "Deprecated".

## Supported frameworks

- The packages target every .NET release that is in Microsoft's support window when the version ships: now `net8.0`, `net9.0`, `net10.0` and `net11.0`.
- Each is built against the first release of its own ASP.NET Core major, so a consumer is asked for no more than its major needs.
- The suite runs on all four.
- .NET 8 and .NET 9 reached end of support in November 2026. They are still targeted until they are dropped.
- A TFM is dropped in a minor version of the preview line (a major after 1.0), announced in the changelog one release earlier.
- Behavior that differs by framework is listed in the README's requirements.

## Cutting a release

1. Update `CHANGELOG.md`: move "Unreleased" under the new version with its date.
2. Set `Version` in `ModRouter.Package.props`.
3. Build and test on all four frameworks (`.github/workflows/ci.yml` runs exactly this) and pack both packages in Release.
4. Check the packed `ModRouter` package: `lib/` for the four frameworks, `analyzers/dotnet/cs/ModRouter.Generators.dll`, `staticwebassets/mod-router.js` and
   `staticwebassets/mod-router-transitions.js`,
   `README.md`, `icon.png`, and no dependency on anything but the ASP.NET Core Components packages.
5. Tag the commit `modrouter-v{version}` and push the tag. `.github/workflows/release.yml` then:
   - builds, tests, packs and checks the packages again;
   - pushes the `.nupkg` and `.snupkg` files to nuget.org;
   - creates a GitHub release whose notes are the changelog section.

   The workflow refuses a tag that does not match `Version` or a version without a changelog section. A pre-release version (one with a `-`) is marked as a pre-release.

To rehearse a release without publishing, run the **Release** workflow by hand from the Actions tab: it does everything except the push and the release.

### One-time setup

The release workflow publishes with [NuGet trusted publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing), so no API key is stored anywhere.

1. Create the account at nuget.org. Check that the package ids `ModRouter` and `ModRouter.Server` are free before the first release. A published version
   cannot be deleted or reused (it can be unlisted), so check the version too.
2. At nuget.org, open your profile name, then **Trusted Publishing**, and add a policy for the owner of the packages (you, or an organization):
   repository owner `modrouter`, repository `blazor-modrouter`, workflow file `release.yml` (the file name only), no environment, and the scopes
   to push new packages and new package versions for the glob `ModRouter*`.
3. Store your nuget.org **profile name** (not your email address) as the repository secret `NUGET_USER` (Settings, Secrets and variables, Actions).

When the workflow runs for a tag:

1. GitHub issues it a short-lived OIDC token.
2. nuget.org checks the token against the policy and returns an API key valid for one hour.
3. The workflow asks for the key right before the push.

A policy for a private repository starts as active for 7 days and becomes permanent after its first successful publish. This repository is public, so that does not apply.
