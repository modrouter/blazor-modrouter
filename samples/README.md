# Samples

Apps that show ModRouter working. [Which sample shows what](../ModRouter/docs/samples.md).

Run one from the repository root with its folder, for example:

```bash
dotnet run --project samples/Crm --urls http://localhost:5401
```

Open `Samples.slnx` to work on them in Visual Studio.

Every sample has a smoke check that starts it and drives it in headless Chrome (Node 22+ and Chrome):

```bash
node samples/tools/smoke.mjs
```
