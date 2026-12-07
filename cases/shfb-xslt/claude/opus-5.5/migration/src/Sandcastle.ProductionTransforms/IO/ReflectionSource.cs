using System.Xml;

namespace Sandcastle.ProductionTransforms;

/// <summary>
/// The input document for a transform. It is a source that can be opened more than once, not a single
/// <see cref="XmlReader"/> or an <see cref="System.Xml.Linq.XDocument"/>.
/// </summary>
/// <remarks>
/// <para>Why: ApplyVSDocModel and CreateVSToc look up other apis by id (<c>xsl:key</c>), so they need random
/// access to the whole document. Loading a reflection file of several hundred MB into an XDocument or
/// XPathDocument costs several times its size in memory. These transforms read the source twice instead.
/// The first pass streams it and builds a compact index of just the fields the lookups need. The second pass
/// streams it again and writes the output one <c>&lt;api&gt;</c> at a time. That needs a source that can be
/// reopened. A file path is the common case, and a stream factory covers anything else.</para>
/// <para>Readers match XslTransform.exe: <c>IgnoreWhitespace = true</c> (rule ENG-1), no DTD processing.</para>
/// </remarks>
public sealed class ReflectionSource
{
    private readonly Func<Stream> open;

    private ReflectionSource(Func<Stream> open, string description)
    {
        this.open = open;
        Description = description;
    }

    /// <summary>A short description of the source, for messages.</summary>
    public string Description { get; }

    /// <summary>A source backed by a file, which is opened for each pass.</summary>
    public static ReflectionSource FromFile(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        string full = Path.GetFullPath(path);
        return new ReflectionSource(() => new FileStream(full, FileMode.Open, FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete, 1 << 16), full);
    }

    /// <summary>A source backed by a factory that returns a new stream, positioned at the start, for each pass.
    /// The transform disposes each stream.</summary>
    public static ReflectionSource FromStreamFactory(Func<Stream> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        return new ReflectionSource(open, "stream");
    }

    /// <summary>A source backed by an in-memory XML string, useful for tests and small documents.</summary>
    public static ReflectionSource FromString(string xml)
    {
        ArgumentNullException.ThrowIfNull(xml);
        var bytes = System.Text.Encoding.UTF8.GetBytes(xml);
        return new ReflectionSource(() => new MemoryStream(bytes, false), "string");
    }

    internal XmlReader OpenReader() => XmlReader.Create(open(), new XmlReaderSettings
    {
        IgnoreWhitespace = true,
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        CloseInput = true,
    });
}
