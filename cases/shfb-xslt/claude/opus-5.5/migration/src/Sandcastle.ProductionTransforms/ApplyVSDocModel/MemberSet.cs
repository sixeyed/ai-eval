namespace Sandcastle.ProductionTransforms.ApplyVSDocModel;

/// <summary>
/// A list of member nodes in document order, as the stylesheet's member-list variables hold them, plus an
/// index by <c>apidata/@name</c>. Every overload-set test requires a matching name, so the index narrows the
/// candidates for each member to a few, instead of scanning the whole list. A scan would be quadratic in the
/// size of a type, and real types list hundreds of inherited members.
/// </summary>
internal sealed class MemberSet(IReadOnlyList<Node> items)
{
    private Dictionary<string, List<Node>>? byName;

    public IReadOnlyList<Node> Items { get; } = items;

    /// <summary>The members that share at least one <c>apidata/@name</c> with <paramref name="current"/>, in
    /// document order. This is a superset of any overload set, so callers still apply the full test.</summary>
    public IEnumerable<Node> SameNameCandidates(Node current)
    {
        byName ??= BuildIndex();

        List<Node>? single = null;
        List<List<Node>>? several = null;

        foreach(var name in current.Names.Distinct(StringComparer.Ordinal))
            if(byName.TryGetValue(name, out var list))
            {
                if(single == null)
                    single = list;
                else
                    (several ??= [single]).Add(list);
            }

        if(single == null)
            return [];

        // A member with several names (rare) can appear in more than one list
        return several == null ? single : several.SelectMany(l => l).Distinct().OrderBy(n => n.Order);
    }

    private Dictionary<string, List<Node>> BuildIndex()
    {
        var index = new Dictionary<string, List<Node>>(StringComparer.Ordinal);

        foreach(var node in Items)
            foreach(var name in node.Names.Distinct(StringComparer.Ordinal))
            {
                if(!index.TryGetValue(name, out var list))
                    index[name] = list = [];

                list.Add(node);
            }

        return index;
    }
}
