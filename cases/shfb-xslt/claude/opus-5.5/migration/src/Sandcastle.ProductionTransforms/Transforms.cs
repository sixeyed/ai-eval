namespace Sandcastle.ProductionTransforms;

/// <summary>
/// One entry point per original stylesheet in SHFB's ProductionTransforms folder. Each one reads a
/// <see cref="ReflectionSource"/>, applies the options (the stylesheet's <c>xsl:param</c> values), and writes
/// UTF-8 XML to the output stream. No XSLT is used at run time.
/// </summary>
public static class Transforms
{
    /// <summary>ReflectionToManifest.xsl: reflection data to a topic manifest. It has no parameters.</summary>
    /// <param name="input">The reflection data (normally reflection.xml).</param>
    /// <param name="output">Receives manifest.xml. Left open.</param>
    public static void ReflectionToManifest(ReflectionSource input, Stream output)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        global::Sandcastle.ProductionTransforms.ReflectionToManifest.ReflectionToManifestTransform.Run(input, output);
    }
}
