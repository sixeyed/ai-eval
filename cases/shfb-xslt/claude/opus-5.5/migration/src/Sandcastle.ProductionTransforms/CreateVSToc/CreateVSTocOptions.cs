using Sandcastle.ProductionTransforms.Xslt;

namespace Sandcastle.ProductionTransforms;

/// <summary>Parameters for CreateVSToc.xsl.</summary>
public sealed class CreateVSTocOptions
{
    /// <summary><c>projectName</c>. When it is non-empty, <c>projectName + "_"</c> prefixes the component names of
    /// types and members (TOC-1). It also forms the root and namespace topics' <c>project</c> attribute.
    /// Default empty.</summary>
    public string ProjectName { get; init; } = String.Empty;

    /// <summary><c>maxProjectNameLength</c> (default 499). Component names of this length or longer are
    /// shortened (TOC-13). NaN, which comes from a non-numeric argument, turns shortening off, because
    /// XPath comparisons with NaN are false.</summary>
    public double MaxProjectNameLength { get; init; } = 499;

    /// <summary>Builds options from XSLT-style string arguments (<c>maxProjectNameLength</c> is converted with
    /// XPath's <c>number()</c>). Unknown names are ignored.</summary>
    public static CreateVSTocOptions FromXsltArguments(IReadOnlyDictionary<string, string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        return new CreateVSTocOptions
        {
            ProjectName = arguments.TryGetValue("projectName", out var p) ? p : String.Empty,
            MaxProjectNameLength = arguments.TryGetValue("maxProjectNameLength", out var m) ? XPath.Number(m) : 499,
        };
    }
}
