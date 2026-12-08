# CRM for iPhone

## What it shows

The sample CRM's data as an app that looks and behaves like a native iPhone app, following Apple's Human Interface Guidelines. It is live at https://modrouter.github.io/blazor-modrouter/crm-mobile/; open it on a phone, or on a desktop, where it is drawn inside a phone frame.

- **iOS transitions:** screens push and pop with [live transitions](../../ModRouter/docs/transitions.md), and you can swipe from the left edge to go back. Editing and signing in come up as sheets, from a custom preset in `wwwroot/app.js`.
- **A tab bar with its own stack per tab:** switching tabs keeps your place, and tapping the lit tab goes back to its first screen. The tabs share one browser history; `Shell/AppStack.cs` keeps track of which screen is under which.
- **Router features behind native controls:** the search field and filter are the query string, the segmented control on an account is a set of nested routes, discarding an edit is a leave guard asking through an action sheet, and Settings uses guards and loaders (with switches that make the network slow or offline).
- **The details:** large titles that collapse, grouped lists, light and dark following the system, safe areas, reduced motion, and Add to Home Screen.

It has no UI library and no guide panel; for the features explained one at a time, see the [sample CRM](../Crm), whose data and routing classes this app compiles in.

## Run it

From the repository root:

```bash
dotnet run --project samples/CrmMobile
```

It listens on http://localhost:5402. To try it on a phone on the same network, listen on all addresses and open your computer's address from the phone (this exposes the app to everyone on that network while it runs):

```bash
dotnet run --project samples/CrmMobile --urls http://0.0.0.0:5402
```

On an iPhone, Share, then Add to Home Screen, opens it without Safari's bars. It uses the San Francisco font on Apple devices and the system font elsewhere. It is checked in headless Chrome; Safari's own edge swipe has not been checked on a device.

## Read these files first

- [`Program.cs`](Program.cs): registration and the transition options
- [`MobileRoutes.cs`](MobileRoutes.cs): the whole route table
- [`Shell/AppStack.cs`](Shell/AppStack.cs): the per-tab navigation stacks
- [`Ui/Screen.razor`](Ui/Screen.razor): the navigation bar and large title
- [`wwwroot/app.js`](wwwroot/app.js): the sheet transition

## Docs

[Transitions](../../ModRouter/docs/transitions.md) covers the presets, swipe-back, kept pages and custom presets.
