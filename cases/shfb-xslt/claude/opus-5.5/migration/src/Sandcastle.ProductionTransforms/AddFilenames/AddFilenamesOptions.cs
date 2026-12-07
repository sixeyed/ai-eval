namespace Sandcastle.ProductionTransforms;

/// <summary>The naming methods AddFilenames.xsl recognises in its <c>namingMethod</c> parameter.</summary>
public enum NamingMethod
{
    /// <summary><c>Guid</c>: an MD5 hash of the topic id, formatted as a GUID (rule AF-4). The default.</summary>
    Guid,

    /// <summary><c>MemberName</c>: the id without parameters, invalid filename characters replaced with
    /// underscores, de-duplicated with a numeric suffix (AF-5, AF-6, AF-9).</summary>
    MemberName,

    /// <summary><c>HashedMemberName</c>: the .NET Framework hash code of the member name, in hex (AF-7).</summary>
    HashedMemberName,

    /// <summary>Any other value, such as <c>guid</c> or an empty string. The script falls through: the id
    /// without parameters, with no character replacement and no hashing, de-duplicated (AF-8). Kept as is.</summary>
    Unrecognized,
}

/// <summary>Parameters for AddFilenames.xsl.</summary>
public sealed class AddFilenamesOptions
{
    /// <summary>How topic file names are generated. Default <see cref="NamingMethod.Guid"/>, as in the
    /// stylesheet's <c>&lt;xsl:param name="namingMethod" select="'Guid'"/&gt;</c>.</summary>
    public NamingMethod NamingMethod { get; init; } = NamingMethod.Guid;

    /// <summary>Receives the script's "Unique name ... generated for ..." messages (AF-11). The script wrote
    /// them to standard output. The console tool passes its standard output here; the library default (null)
    /// discards them, so a library caller's console isn't written to unasked.</summary>
    public TextWriter? Log { get; init; }

    /// <summary>Builds options from XSLT-style string arguments, exactly as the stylesheet interprets them.
    /// <c>namingMethod</c> is compared case-sensitively (AF-3). Unknown names are ignored (ENG-3).</summary>
    public static AddFilenamesOptions FromXsltArguments(IReadOnlyDictionary<string, string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        if(!arguments.TryGetValue("namingMethod", out var value))
            return new AddFilenamesOptions();

        return new AddFilenamesOptions
        {
            NamingMethod = value switch
            {
                "Guid" => NamingMethod.Guid,
                "MemberName" => NamingMethod.MemberName,
                "HashedMemberName" => NamingMethod.HashedMemberName,
                _ => NamingMethod.Unrecognized,
            }
        };
    }
}
