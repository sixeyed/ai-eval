namespace Sandcastle.ProductionTransforms.IO;

/// <summary>Shares equal strings across the index. Reflection data repeats the same ids, names and
/// groups many times; one copy of each saves most of the index's string memory.</summary>
internal sealed class StringPool
{
    private readonly HashSet<string> strings = new(StringComparer.Ordinal);

    public string? Get(string? s)
    {
        if(s == null)
            return null;

        if(strings.TryGetValue(s, out var existing))
            return existing;

        strings.Add(s);
        return s;
    }
}
