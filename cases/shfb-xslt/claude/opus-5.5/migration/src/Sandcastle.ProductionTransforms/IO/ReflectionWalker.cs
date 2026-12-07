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

    /// <summary>
    /// When true, the walk fails on any namespace declaration in the input. A stylesheet that copies source
    /// nodes (<c>xsl:copy-of</c>) copies every in-scope namespace node onto each copy, which the port doesn't
    /// reproduce. MRefBuilder never writes namespaces, so stages that copy refuse such input rather than
    /// silently write different output.
    /// </summary>
    protected virtual bool RejectNamespaceDeclarations => false;

    private const string XmlnsUri = "http://www.w3.org/2000/xmlns/";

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
                RejectIfDeclaration(reader);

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
                OnAssemblies(Checked((XElement)XNode.ReadFrom(reader)));
            else if(IsNamed(reader, "apis"))
                WalkApis(reader, apisIndex++);
            else
                reader.Skip();
        }

        return true;
    }

    private void WalkApis(XmlReader reader, int index)
    {
        if(RejectNamespaceDeclarations && reader.MoveToFirstAttribute())
        {
            do
                RejectIfDeclaration(reader);
            while(reader.MoveToNextAttribute());

            reader.MoveToElement();
        }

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
                OnApi(Checked((XElement)XNode.ReadFrom(reader)));
            else if(reader.NodeType == XmlNodeType.Element)
                reader.Skip();
            else
                reader.Read();
        }

        reader.Read();
        OnApisEnd(index);
    }

    private void RejectIfDeclaration(XmlReader reader)
    {
        if(RejectNamespaceDeclarations && reader.NamespaceURI == XmlnsUri)
            throw NamespacesNotSupported(reader.Name);
    }

    private XElement Checked(XElement e)
    {
        if(RejectNamespaceDeclarations)
            foreach(var d in e.DescendantsAndSelf())
                foreach(var a in d.Attributes())
                    if(a.IsNamespaceDeclaration)
                        throw NamespacesNotSupported(a.ToString());

        return e;
    }

    private static InvalidDataException NamespacesNotSupported(string declaration) =>
        new($"The input declares an XML namespace ({declaration}). Reflection data from MRefBuilder has none, " +
            "and this transform doesn't reproduce how XSLT copies namespace nodes, so it can't guarantee equivalent output.");

    private static bool IsNamed(XmlReader reader, string localName) =>
        reader.LocalName == localName && reader.NamespaceURI.Length == 0;
}
