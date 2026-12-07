using System.Security.Cryptography.Xml;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Sandcastle.ProductionTransforms.Tests.Harness;

/// <summary>
/// The task's equivalence definition: documents match after XML canonicalisation (C14N), ignoring attribute
/// order and insignificant (whitespace-only) text nodes. Element order, attribute values and text all matter.
/// </summary>
public static partial class XmlEquivalence
{
    public static string Canonicalize(Stream xml)
    {
        var doc = new XmlDocument { PreserveWhitespace = false, XmlResolver = null };

        using(var reader = XmlReader.Create(xml, new XmlReaderSettings { IgnoreWhitespace = true, DtdProcessing = DtdProcessing.Prohibit }))
            doc.Load(reader);

        var c14n = new XmlDsigC14NTransform(false);
        c14n.LoadInput(doc);

        using var output = (Stream)c14n.GetOutput(typeof(Stream));
        using var sr = new StreamReader(output, Encoding.UTF8);
        return sr.ReadToEnd();
    }

    public static string Canonicalize(string path)
    {
        using var fs = File.OpenRead(path);
        return Canonicalize(fs);
    }

    public static string CanonicalizeString(string xml) => Canonicalize(new MemoryStream(Encoding.UTF8.GetBytes(xml)));

    /// <summary>Asserts equivalence and, on failure, reports the first difference with the nearest id.</summary>
    public static void AssertEquivalent(string expectedCanonical, string actualCanonical, string label)
    {
        if(expectedCanonical == actualCanonical)
            return;

        Assert.Fail($"{label}: output is not equivalent.\n{Describe(expectedCanonical, actualCanonical)}");
    }

    public static void AssertEquivalentFiles(string expectedPath, string actualPath) =>
        AssertEquivalent(Canonicalize(expectedPath), Canonicalize(actualPath), Path.GetFileName(expectedPath));

    /// <summary>Restricts both documents to the elements selected by <paramref name="keep"/> before comparing.</summary>
    public static void AssertEquivalentWhere(string expectedPath, string actualPath, string rootChild, Func<XElement, bool> keep)
    {
        static string Filter(string path, string rootChild, Func<XElement, bool> keep)
        {
            var doc = XDocument.Load(path);
            var parent = doc.Root!.Element(rootChild) ?? doc.Root!;
            parent.Elements().Where(e => !keep(e)).ToList().ForEach(e => e.Remove());
            return CanonicalizeString(doc.ToString());
        }

        AssertEquivalent(Filter(expectedPath, rootChild, keep), Filter(actualPath, rootChild, keep), Path.GetFileName(expectedPath));
    }

    private static string Describe(string expected, string actual)
    {
        // Break canonical output at tag boundaries so we can report a line-based diff.
        string[] e = SplitTags(expected), a = SplitTags(actual);
        int i = 0;

        while(i < e.Length && i < a.Length && e[i] == a[i])
            i++;

        string? nearestId = null;

        for(int j = Math.Min(i, e.Length - 1); j >= 0 && nearestId == null; j--)
        {
            var m = IdRegex().Match(e[j]);

            if(m.Success)
                nearestId = m.Groups[1].Value;
        }

        var sb = new StringBuilder();
        sb.AppendLine($"First difference at token {i} (nearest id: {nearestId ?? "<none>"})");

        for(int j = Math.Max(0, i - 2); j < Math.Min(e.Length, i + 3); j++)
            sb.AppendLine((j == i ? "- " : "  ") + e[j]);

        sb.AppendLine("actual:");

        for(int j = Math.Max(0, i - 2); j < Math.Min(a.Length, i + 3); j++)
            sb.AppendLine((j == i ? "+ " : "  ") + a[j]);

        return sb.ToString();
    }

    private static string[] SplitTags(string s) => s.Replace("><", ">\n<").Split('\n');

    [GeneratedRegex("\\bid=\"([^\"]*)\"")]
    private static partial Regex IdRegex();
}
