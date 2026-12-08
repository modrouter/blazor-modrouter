using System.Net;
using System.Net.Http.Json;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.Streaming;

/// <summary>The calls to the bookshop's API. Every one takes a token: canceling it abandons the request, and the server stops.</summary>
public sealed class BookshopApi(HttpClient http, QuerySpeed speed)
{
    /// <summary>The book, or null when there is none. Quick.</summary>
    public async Task<Book?> BookAsync(int id, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync($"api/books/{id}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<Book>(cancellationToken);
    }

    /// <summary>Who wrote it.</summary>
    public Task<Author> AuthorAsync(int id, CancellationToken cancellationToken) => SlowAsync<Author>($"api/books/{id}/author", "", cancellationToken);

    /// <summary>What it costs. <paramref name="fail"/> makes the server refuse, to show a failed value.</summary>
    public Task<Price> PriceAsync(int id, bool fail, CancellationToken cancellationToken)
        => SlowAsync<Price>($"api/books/{id}/price", fail ? "&fail=true" : "", cancellationToken);

    /// <summary>How many are on the shelf.</summary>
    public Task<Stock> StockAsync(int id, CancellationToken cancellationToken) => SlowAsync<Stock>($"api/books/{id}/stock", "", cancellationToken);

    /// <summary>What readers said.</summary>
    public Task<Reviews> ReviewsAsync(int id, CancellationToken cancellationToken) => SlowAsync<Reviews>($"api/books/{id}/reviews", "", cancellationToken);

    /// <summary>The search results, one at a time as the server finds them.</summary>
    public IAsyncEnumerable<Hit> SearchAsync(string words, bool breaks, CancellationToken cancellationToken = default)
        => http.GetFromJsonAsAsyncEnumerable<Hit>($"api/search?q={Uri.EscapeDataString(words)}&step={speed.StepMs}{(breaks ? "&breaks=true" : "")}", cancellationToken)!;

    /// <summary>How many slow queries the server is running.</summary>
    public Task<int> RunningAsync(CancellationToken cancellationToken) => http.GetFromJsonAsync<int>("api/queries/running", cancellationToken);

    async Task<T> SlowAsync<T>(string path, string more, CancellationToken cancellationToken)
        => (await http.GetFromJsonAsync<T>($"{path}?step={speed.StepMs}{more}", cancellationToken))!;
}
