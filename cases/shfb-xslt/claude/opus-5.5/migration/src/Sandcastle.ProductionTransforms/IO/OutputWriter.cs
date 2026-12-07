using System.Text;
using System.Xml;

namespace Sandcastle.ProductionTransforms.IO;

/// <summary>
/// Output that matches what XslCompiledTransform writes for the stylesheets' <c>&lt;xsl:output indent="yes"
/// encoding="UTF-8"/&gt;</c>: an XML declaration, UTF-8 with a BOM, and two-space indentation.
/// </summary>
internal static class OutputWriter
{
    public static XmlWriter Create(Stream output) => XmlWriter.Create(output, new XmlWriterSettings
    {
        Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
        Indent = true,
        IndentChars = "  ",
        CloseOutput = false,
    });
}
