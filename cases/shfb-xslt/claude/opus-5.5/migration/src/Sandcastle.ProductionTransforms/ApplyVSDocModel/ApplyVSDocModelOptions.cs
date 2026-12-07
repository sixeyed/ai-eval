using Sandcastle.ProductionTransforms.Xslt;

namespace Sandcastle.ProductionTransforms;

/// <summary>Parameters for ApplyVSDocModel.xsl.</summary>
public sealed class ApplyVSDocModelOptions
{
    /// <summary><c>project</c>. When <c>normalize-space(project)</c> is non-empty, a root topic
    /// <c>R:{project}</c> is added, using the raw, un-normalised value (AVD-3). Default empty.</summary>
    public string Project { get; init; } = String.Empty;

    /// <summary><c>IncludeAllMembersTopic</c>: add an AllMembers topic per type and leave the members out of the
    /// type topic. The stylesheet tests <c>$IncludeAllMembersTopic != 'false'</c>, so only the exact string
    /// <c>false</c> turns it off (TT-1). Default false.</summary>
    public bool IncludeAllMembersTopic { get; init; }

    /// <summary><c>derivedTypesLimit</c>: a type with more descendents than this gets a DerivedTypes topic.
    /// Null (the default) means never (TT-2): the stylesheet's default is the empty string, which converts to
    /// NaN, and every comparison with NaN is false.</summary>
    public int? DerivedTypesLimit { get; init; }

    /// <summary>Builds options from XSLT-style string arguments, exactly as the stylesheet interprets them.
    /// Unknown names are ignored.</summary>
    public static ApplyVSDocModelOptions FromXsltArguments(IReadOnlyDictionary<string, string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        return new ApplyVSDocModelOptions
        {
            Project = arguments.TryGetValue("project", out var p) ? p : String.Empty,
            IncludeAllMembersTopic = arguments.TryGetValue("IncludeAllMembersTopic", out var a) && a != "false",
            DerivedTypesLimit = arguments.TryGetValue("derivedTypesLimit", out var d) ? ToLimit(XPath.Number(d)) : null,
        };
    }

    /// <summary><c>count &gt; number($derivedTypesLimit)</c> as an integer limit. A count is an integer, so
    /// <c>count &gt; x</c> holds exactly when <c>count &gt; floor(x)</c>. NaN, from an empty or non-numeric
    /// value, is never exceeded.</summary>
    internal static int? ToLimit(double value) =>
        double.IsNaN(value) ? null : (int)Math.Clamp(Math.Floor(value), int.MinValue, int.MaxValue);
}
