namespace Sandcastle.ProductionTransforms.IO;

/// <summary>
/// The lookup behind <c>xsl:key(..., use="@id")</c>. Ids are almost always unique, so a single record is
/// stored directly. A per-id list is made only for duplicates, which the stylesheets return in document order.
/// </summary>
internal sealed class IdLookup<T> where T : class
{
    private readonly Dictionary<string, T> single = new(StringComparer.Ordinal);
    private Dictionary<string, List<T>>? duplicates;

    /// <summary>Adds an item. Items must be added in document order.</summary>
    public void Add(string id, T item)
    {
        if(single.TryAdd(id, item))
            return;

        duplicates ??= new(StringComparer.Ordinal);

        if(!duplicates.TryGetValue(id, out var list))
            duplicates[id] = list = [single[id]];

        list.Add(item);
    }

    public IReadOnlyList<T> Get(string? id)
    {
        if(id == null || !single.TryGetValue(id, out var item))
            return [];

        return duplicates != null && duplicates.TryGetValue(id, out var list) ? list : [item];
    }
}
