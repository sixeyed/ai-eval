using Sandcastle.ProductionTransforms.IO;
using System.Xml.Linq;

namespace Sandcastle.ProductionTransforms.ApplyVSDocModel;

/// <summary>
/// A compact, immutable snapshot of a small element, which the index keeps in place of an XElement.
/// <see cref="Create"/> returns a new, parentless XElement each time, so callers can add it to an output
/// tree freely. An element with only attributes is stored as name/value pairs. Anything else (child
/// elements, text, namespace declarations) is stored as a detached XElement and cloned.
/// </summary>
internal sealed class CompactElement
{
    private readonly XName? name;
    private readonly KeyValuePair<XName, string>[]? attributes;
    private readonly XElement? element;

    private CompactElement(XName name, KeyValuePair<XName, string>[] attributes)
    {
        this.name = name;
        this.attributes = attributes;
    }

    private CompactElement(XElement element) => this.element = element;

    public static CompactElement From(XElement e, StringPool pool)
    {
        if(e.IsEmpty && !e.Attributes().Any(a => a.IsNamespaceDeclaration))
            return new CompactElement(e.Name, [.. e.Attributes().Select(a => new KeyValuePair<XName, string>(a.Name, pool.Get(a.Value)!))]);

        return new CompactElement(new XElement(e));
    }

    public XElement Create()
    {
        if(element != null)
            return new XElement(element);

        var result = new XElement(name!);

        foreach(var (n, v) in attributes!)
            result.Add(new XAttribute(n, v));

        return result;
    }
}
