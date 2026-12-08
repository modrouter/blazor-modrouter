namespace ModRouter.Samples.Streaming.Api;

/// <summary>Runs the pretend queries and counts the ones still running, so the app can show that leaving a page stops them.</summary>
public sealed class QueryLog
{
    int _running;

    /// <summary>How many queries are running now.</summary>
    public int Running => Volatile.Read(ref _running);

    /// <summary>Answers after <paramref name="steps"/> steps, unless the caller goes away first.</summary>
    public async Task<T> RunAsync<T>(int steps, int stepMs, T answer, CancellationToken aborted)
    {
        Interlocked.Increment(ref _running);

        try
        {
            await Task.Delay(steps * Math.Clamp(stepMs, 0, 5000), aborted);

            return answer;
        }
        finally
        {
            Interlocked.Decrement(ref _running);
        }
    }
}
