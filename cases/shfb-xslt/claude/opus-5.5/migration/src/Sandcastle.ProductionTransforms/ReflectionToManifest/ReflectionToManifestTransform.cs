using System.Xml;
using System.Xml.Linq;
using Sandcastle.ProductionTransforms.IO;

namespace Sandcastle.ProductionTransforms.ReflectionToManifest;

/// <summary>
/// Port of ReflectionToManifest.xsl: one <c>&lt;topic id type="API"/&gt;</c> per api that doesn't have a
/// <c>topicdata/@notopic</c> attribute, in document order. Single streaming pass.
/// </summary>
/// <remarks>The stylesheet declares <c>&lt;xsl:key name="index"&gt;</c> but never uses it (RTM-4), so it isn't ported.</remarks>
internal sealed class ReflectionToManifestTransform(XmlWriter writer) : ReflectionWalker
{
    public static void Run(ReflectionSource input, Stream output)
    {
        using var reader = input.OpenReader();
        using var writer = OutputWriter.Create(output);

        // <xsl:template match="/"><topics>: the root element is always written (RTM-1)
        writer.WriteStartElement("topics");
        new ReflectionToManifestTransform(writer).Walk(reader);
        writer.WriteEndElement();
    }

    protected override void OnApi(XElement api)
    {
        // <xsl:if test="not(topicdata/@notopic)">: the attribute's presence counts, not its value (RTM-3)
        if(api.Elements("topicdata").Any(t => t.Attribute("notopic") != null))
            return;

        // RTM-2
        writer.WriteStartElement("topic");
        writer.WriteAttributeString("id", (string?)api.Attribute("id") ?? String.Empty);
        writer.WriteAttributeString("type", "API");
        writer.WriteEndElement();
    }
}
