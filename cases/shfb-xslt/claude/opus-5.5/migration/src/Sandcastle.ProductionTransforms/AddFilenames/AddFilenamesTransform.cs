using System.Xml;
using System.Xml.Linq;
using Sandcastle.ProductionTransforms.IO;

namespace Sandcastle.ProductionTransforms.AddFilenames;

/// <summary>
/// Port of AddFilenames.xsl. Single streaming pass:
/// <code>
/// &lt;reflection {/reflection/@*}&gt;{/reflection/assemblies}&lt;apis&gt;
///   for each /reflection/apis/api: &lt;api {@*}&gt;{*}&lt;file name="{GetFileName(@id)}"/&gt;&lt;/api&gt;
/// &lt;/apis&gt;&lt;/reflection&gt;
/// </code>
/// </summary>
internal sealed class AddFilenamesTransform(XmlWriter writer, FileNameGenerator names) : ReflectionWalker
{
    /// <summary>This stage copies source nodes (see <see cref="ReflectionWalker"/>).</summary>
    protected override bool RejectNamespaceDeclarations => true;

    private bool apisStarted;

    public static void Run(ReflectionSource input, Stream output, AddFilenamesOptions options)
    {
        using var reader = input.OpenReader();
        using var writer = OutputWriter.Create(output);

        var transform = new AddFilenamesTransform(writer, new FileNameGenerator(options.NamingMethod, options.Log ?? TextWriter.Null));

        // AF-14: the stylesheet doesn't exclude its namespaces, so its literal result elements carry them
        writer.WriteStartElement("reflection");
        writer.WriteAttributeString("xmlns", "msxsl", null, "urn:schemas-microsoft-com:xslt");
        writer.WriteAttributeString("xmlns", "ddue", null, "urn:ddue-extensions");
        transform.Walk(reader);

        // <apis> is a literal result element, so it's written even when the input has no apis (AF-1)
        transform.StartApis();
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    protected override void OnRoot(IReadOnlyList<XAttribute> attributes)
    {
        // <xsl:copy-of select="/reflection/@*"/> (AF-1)
        foreach(var a in attributes)
            writer.WriteAttributeString(a.Name.LocalName, a.Name.NamespaceName, a.Value);
    }

    protected override void OnAssemblies(XElement assemblies)
    {
        // <xsl:copy-of select="/reflection/assemblies"/> comes before <apis>. Reflection files always put
        // assemblies first. If one comes after an apis element, streaming would put it in the wrong place, so
        // this port fails rather than produce different output. NOTES.md records the limitation.
        if(apisStarted)
            throw new InvalidDataException("AddFilenames: an <assemblies> element after <apis> is not supported by the streaming port.");

        assemblies.WriteTo(writer);
    }

    protected override void OnApisStart(int index) => StartApis();

    protected override void OnApi(XElement api)
    {
        // <api><xsl:copy-of select="@*"/><xsl:copy-of select="*"/><file name="..."/></api> (AF-2):
        // element children only, so text directly inside <api> is dropped
        writer.WriteStartElement("api");

        foreach(var a in api.Attributes())
            writer.WriteAttributeString(a.Name.LocalName, a.Name.NamespaceName, a.Value);

        foreach(var child in api.Elements())
            child.WriteTo(writer);

        // {ddue:GetFileName(@id, $namingMethod)}: a missing @id is the empty string
        writer.WriteStartElement("file");
        writer.WriteAttributeString("name", names.GetFileName((string?)api.Attribute("id") ?? String.Empty));
        writer.WriteEndElement();

        writer.WriteEndElement();
    }

    private void StartApis()
    {
        if(apisStarted)
            return;

        apisStarted = true;
        writer.WriteStartElement("apis");
    }
}
