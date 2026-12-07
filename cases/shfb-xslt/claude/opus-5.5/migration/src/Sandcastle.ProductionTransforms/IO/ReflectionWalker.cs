using System.Xml;
using System.Xml.Linq;

namespace Sandcastle.ProductionTransforms.IO;

/// <summary>
/// Streams a reflection document, materialising only one top-level piece at a time: each
/// <c>/reflection/assemblies</c> element, and each <c>/reflection/apis/api</c> element.
/// </summary>
/// <remarks>
/// The stylesheets select by absolute path (<c>/reflection/apis/api</c>). A document whose root isn't an
/// un-namespaced <c>reflection</c> element matches nothing. Other root children, and non-<c>api</c>
/// children of <c>apis</c>, are never selected, so they are skipped without being materialised.
/// </remarks>
internal abstract class ReflectionWalker
{
    /// <summary>Called once with the root element's attributes when the root is <c>reflection</c>.</summary>
    protected virtual void OnRoot(IReadOnlyList<XAttribute> attributes) { }

    protected virtual void OnAssemblies(XElement assemblies) { }

    protected virtual void OnApisStart(int index) { }

    protected virtual void OnApi(XElement api) { }

    protected virtual void OnApisEnd(int index) { }

    /// <summary>Walks the document. Returns false when the root isn't <c>reflection</c>.</summary>
    public bool Walk(XmlReader reader)
    {
        if(reader.MoveToContent() != XmlNodeType.Element || !IsNamed(reader, "reflection"))
            return false;

        var attributes = new List<XAttribute>();

        if(reader.MoveToFirstAttribute())
        {
            do
            {
                if(!reader.IsDefault)
                    attributes.Add(new XAttribute(XName.Get(reader.LocalName, reader.NamespaceURI), reader.Value));
            } while(reader.MoveToNextAttribute());

            reader.MoveToElement();
        }

        OnRoot(attributes);

        if(reader.IsEmptyElement)
            return true;

        reader.Read();
        int apisIndex = 0;

        while(reader.NodeType != XmlNodeType.EndElement && !reader.EOF)
        {
            if(reader.NodeType != XmlNodeType.Element)
            {
                reader.Read();
                continue;
            }

            if(IsNamed(reader, "assemblies"))
                OnAssemblies((XElement)XNode.ReadFrom(reader));
            else if(IsNamed(reader, "apis"))
                WalkApis(reader, apisIndex++);
            else
                reader.Skip();
        }

        return true;
    }

    private void WalkApis(XmlReader reader, int index)
    {
        OnApisStart(index);

        if(reader.IsEmptyElement)
        {
            reader.Read();
            OnApisEnd(index);
            return;
        }

        reader.Read();

        while(reader.NodeType != XmlNodeType.EndElement && !reader.EOF)
        {
            if(reader.NodeType == XmlNodeType.Element && IsNamed(reader, "api"))
                OnApi((XElement)XNode.ReadFrom(reader));
            else if(reader.NodeType == XmlNodeType.Element)
                reader.Skip();
            else
                reader.Read();
        }

        reader.Read();
        OnApisEnd(index);
    }

    private static bool IsNamed(XmlReader reader, string localName) =>
        reader.LocalName == localName && reader.NamespaceURI.Length == 0;
}
