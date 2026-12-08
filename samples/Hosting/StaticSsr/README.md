# Bookshop with static server rendering

## What it shows

The [WebAssembly sample](../WebAssembly)'s app with no interactive render mode: no circuit, no WebAssembly. The router
runs on the server for each request, so loaders and guards run there, a redirect is a 302 and an unknown address a 404.
`blazor.web.js` turns link clicks into enhanced navigation.

What does not happen, because nothing runs in the browser after a page is sent:

- Route titles, focus and scroll handling: the browser tab keeps the document's `<title>`.
- Anything that reacts to a click, so signing in and out are links to endpoints that set and remove a cookie. That
  replaces the sign-in page and the session; the other pages, the guard and the loader are the WebAssembly sample's.

## Run it

From the repository root:

```bash
dotnet run --project samples/Hosting/StaticSsr
```

It listens on http://localhost:5303. In your own app, add the package instead of the project reference:
`dotnet add package ModRouter.Server --prerelease`.

The launch profile runs it in Development. To run it in another environment, `dotnet publish` it and start the
published app: outside Development `dotnet run` serves no scripts or styles.

## Read these files first

- [`Program.cs`](Program.cs): the registrations and the sign-in endpoint
- [`CookieSession.cs`](CookieSession.cs): what the guard asks
- [`Pages/SignInPage.razor`](Pages/SignInPage.razor): a link where the other samples have a button

## Docs

[Hosting](../../../ModRouter/docs/hosting.md).
