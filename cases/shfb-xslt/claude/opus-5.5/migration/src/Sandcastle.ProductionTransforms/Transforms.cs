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

    /// <summary>AddFilenames.xsl: adds a <c>&lt;file name="..."/&gt;</c> to every api.</summary>
    /// <param name="input">The reflection data (normally reflection.nofilenames).</param>
    /// <param name="output">Receives reflection.xml. Left open.</param>
    /// <param name="options">The naming method and log.</param>
    public static void AddFilenames(ReflectionSource input, Stream output, AddFilenamesOptions options)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(options);
        global::Sandcastle.ProductionTransforms.AddFilenames.AddFilenamesTransform.Run(input, output, options);
    }

    /// <summary>CreateVSToc.xsl: reflection data to the intermediate table of contents.</summary>
    /// <param name="input">The reflection data (normally reflection.xml).</param>
    /// <param name="output">Receives toc.xml. Left open.</param>
    /// <param name="options">The project name and maximum component name length.</param>
    public static void CreateVSToc(ReflectionSource input, Stream output, CreateVSTocOptions options)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(options);
        global::Sandcastle.ProductionTransforms.CreateVSToc.CreateVSTocTransform.Run(input, output, options);
    }

    /// <summary>ApplyVSDocModel.xsl: applies the document model (overload, member list, derived type and all
    /// members topics) to raw reflection data.</summary>
    /// <param name="input">The raw reflection data (normally reflection.org). It is read twice.</param>
    /// <param name="output">Receives the transformed data (reflection.ungrouped or reflection.xml). Left open.</param>
    /// <param name="options">The project name, all members topic and derived types settings.</param>
    public static void ApplyVSDocModel(ReflectionSource input, Stream output, ApplyVSDocModelOptions options)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(options);
        global::Sandcastle.ProductionTransforms.ApplyVSDocModel.ApplyVSDocModelTransform.Run(input, output, options);
    }
}
