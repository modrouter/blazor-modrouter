namespace ModRouter.Samples.FluidTransitions;

/// <summary>Someone in the list.</summary>
public sealed record Person(int Id, string Name, string Role);

/// <summary>The people. Only this sample has them.</summary>
public static class Directory
{
    /// <summary>Everyone.</summary>
    public static IReadOnlyList<Person> All { get; } =
    [
        new(1, "Ada Lovelace", "Analyst"),
        new(2, "Grace Hopper", "Compiler author"),
        new(3, "Alan Turing", "Cryptanalyst"),
        new(4, "Katherine Johnson", "Trajectories"),
        new(5, "Edsger Dijkstra", "Shortest paths"),
        new(6, "Barbara Liskov", "Abstraction"),
        new(7, "Donald Knuth", "Typesetting"),
        new(8, "Frances Allen", "Optimizing compilers"),
        new(9, "John McCarthy", "Lisp"),
        new(10, "Margaret Hamilton", "Flight software"),
    ];

    /// <summary>The person with this number, or null.</summary>
    public static Person? Find(int id) => All.FirstOrDefault(person => person.Id == id);
}
