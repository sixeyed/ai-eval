using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Sandcastle.ProductionTransforms.AddFilenames;

/// <summary>
/// Port of <c>GetFileName(id, namingMethod)</c> from AddFilenames.xsl's embedded <c>msxsl:script</c> block,
/// line for line, so that the generated names and their de-duplication order are identical.
/// </summary>
/// <remarks>
/// The script kept its name set in a <c>static</c> field, so it lived as long as the process (AF-12). In
/// XslTransform.exe each process runs one transform, so in practice each run starts empty. This port holds
/// the set per instance, and the transform creates one instance per run. Several runs in one process (the
/// console tool's <c>pipeline</c> command, or library callers) therefore get the same names as separate
/// XslTransform.exe runs would.
/// </remarks>
internal sealed partial class FileNameGenerator(NamingMethod namingMethod, TextWriter log)
{
    private readonly HashSet<string> filenames = new(StringComparer.Ordinal);

    // The script's Regex("[ :.`#<>*?|]")
    [GeneratedRegex("[ :.`#<>*?|]")]
    private static partial Regex InvalidChars();

    public string GetFileName(string id)
    {
        // AF-4: GUID names are neither de-duplicated nor recorded
        if(namingMethod == NamingMethod.Guid)
            return new Guid(MD5.HashData(Encoding.UTF8.GetBytes(id))).ToString();

        // AF-5: remove parameters
        string memberName = id;
        int idx = memberName.IndexOf('(');

        if(idx != -1)
            memberName = memberName[..idx];

        // AF-6 / AF-8: only MemberName replaces invalid characters
        string newName;

        if(namingMethod == NamingMethod.MemberName)
            newName = memberName = InvalidChars().Replace(memberName, "_");
        else
            newName = memberName;

        bool duplicate;
        idx = 0;

        do
        {
            // AF-7: the hash is taken of the current candidate, including a suffixed one
            if(namingMethod == NamingMethod.HashedMemberName)
                newName = String.Format(CultureInfo.InvariantCulture, "{0:X}", NetFxStringHash.Compute(newName));

            duplicate = filenames.Contains(newName);

            if(duplicate)
            {
                // AF-10: Overload: topics may share a name
                if(id.StartsWith("Overload:", StringComparison.Ordinal))
                    duplicate = false;
                else
                {
                    // AF-9: the suffix goes on the member name, never on the hash
                    idx++;
                    newName = String.Format(CultureInfo.InvariantCulture, "{0}_{1}", memberName, idx);
                }
            }
        } while(duplicate);

        // AF-11
        if(idx != 0)
            log.WriteLine("    Unique name {0} generated for {1}", newName, id);

        filenames.Add(newName);
        return newName;
    }
}
