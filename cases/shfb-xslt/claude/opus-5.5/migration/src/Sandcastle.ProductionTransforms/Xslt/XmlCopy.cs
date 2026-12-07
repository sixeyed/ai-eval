using System.Xml.Linq;

namespace Sandcastle.ProductionTransforms.Xslt;

/// <summary>Helpers for XPath's view of attributes: namespace declarations aren't on the attribute axis.</summary>
internal static class XmlCopy
{
    public static IEnumerable<XAttribute> Attributes(XElement e) => e.Attributes().Where(a => !a.IsNamespaceDeclaration);
}
