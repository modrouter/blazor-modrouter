using ModRouter.Samples.Shared;
using ModRouter.Samples.Streaming;
using ModRouter.Samples.Streaming.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<QueryLog>();

var app = builder.Build();

// The quick question: what the book page cannot show without.
app.MapGet("/api/books/{id:int}", async (int id, CancellationToken aborted) =>
{
    await Task.Delay(100, aborted);

    return Catalog.FindBook(id) is { } book ? Results.Ok(book) : Results.NotFound();
});

// The slow ones. "step" is the app's speed control; a request the browser abandons cancels "aborted".
app.MapGet("/api/books/{id:int}/author", (int id, QueryLog log, CancellationToken aborted, int step = 500)
    => About(id, 2, step, log, book => Catalog.FindAuthor(book.AuthorId)!, aborted));

app.MapGet("/api/books/{id:int}/price", async (int id, QueryLog log, CancellationToken aborted, int step = 500, bool fail = false) =>
{
    var price = await About(id, 3, step, log, book => new Price(7.50m + book.Id), aborted);

    return fail ? Results.StatusCode(StatusCodes.Status503ServiceUnavailable) : price;
});

app.MapGet("/api/books/{id:int}/stock", (int id, QueryLog log, CancellationToken aborted, int step = 500)
    => About(id, 5, step, log, book => new Stock(book.Id * 3 % 7 + 1), aborted));

app.MapGet("/api/books/{id:int}/reviews", (int id, QueryLog log, CancellationToken aborted, int step = 500)
    => About(id, 8, step, log, book => new Reviews(book.Id * 11, "Could not put it down."), aborted));

// An IAsyncEnumerable is written to the response as it yields: a JSON array that arrives a piece at a time.
app.MapGet("/api/search", (QueryLog log, CancellationToken aborted, string q = "", int step = 500, bool breaks = false)
    => log.CountAsync(Search.RunAsync(q, step, breaks), aborted));

app.MapGet("/api/queries/running", (QueryLog log) => log.Running);

// A wrong API address is a 404, not the app's page.
app.Map("/api/{**rest}", () => Results.NotFound());

app.MapStaticAssets();
app.MapFallbackToFile("index.html");

app.Run();

// A slow question about a book: 404 at once for a book there is not, else the answer after so many steps.
static async Task<IResult> About<T>(int id, int steps, int step, QueryLog log, Func<Book, T> answer, CancellationToken aborted)
    => Catalog.FindBook(id) is { } book ? Results.Ok(await log.RunAsync(steps, step, answer(book), aborted)) : Results.NotFound();
