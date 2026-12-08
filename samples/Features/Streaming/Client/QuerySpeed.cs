namespace ModRouter.Samples.Streaming;

/// <summary>How slow the pretend server is. It applies from the next query on.</summary>
public sealed class QuerySpeed
{
    /// <summary>One step of a query, in milliseconds.</summary>
    public int StepMs { get; set; } = 500;
}
