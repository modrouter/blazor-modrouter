# iPhone CRM Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans.

**Goal:** `samples/CrmMobile`, an iPhone-style CRM on ModRouter's live transitions.

**Architecture:** Blazor WebAssembly. Compiles `Data/`, `Crm/Routing/RoutingClasses.cs` and `Ui/DialogService.cs` from
`samples/Crm`. `Shell/AppStack.cs` keeps a stack per tab over the one browser history.

**Spec:** `docs/superpowers/specs/2026-12-08-crm-mobile-design.md`

## Global Constraints

- net11.0; every `.razor` has a `.razor.cs`; no UI library; no library changes.
- README headings: What it shows, Run it, Read these files first, Docs. Port 5402.

## Review Focus

- Back after a tab switch goes to the screen below in that tab, not to the other tab.
- A deep link has a working Back and no swipe to nothing.
- Leaving the edit sheet with changes asks once; Keep Editing keeps the text.
- A signed-out visitor to Settings can cancel without a redirect loop.
- Typing in search keeps focus.

## Tasks

- [ ] Shell: project, routes, `AppStack`, layout, tab bar, action sheet.
- [ ] Screens and iOS stylesheet.
- [ ] Verify in a phone-sized browser.
- [ ] Smoke check (`crm-mobile`, covering Review Focus), `Samples.slnx`, docs links, Pages publishing, `404.html`.
- [ ] `dotnet test ModRouter.Test -f net10.0`, smoke, docs build.
