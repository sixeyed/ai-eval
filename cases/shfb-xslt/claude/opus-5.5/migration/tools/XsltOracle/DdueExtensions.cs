using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Sandcastle.ProductionTransforms.AddFilenames;

namespace XsltOracle;

/// <summary>
/// The body of AddFilenames.xsl's <c>msxsl:script</c> block, copied verbatim except for the two changes
/// below. Modern .NET's XslCompiledTransform can't compile script blocks, so the oracle removes the block
/// and registers this class as an extension object for <c>urn:ddue-extensions</c>.
/// <list type="number">
/// <item>The statics became instance fields. The oracle creates one instance per transform, which matches
/// XslTransform.exe running one transform per process.</item>
/// <item><c>newName.GetHashCode()</c> became <c>NetFxStringHash.Compute(newName)</c>, because modern .NET
/// randomises string hashes. See the gap note on <see cref="NetFxStringHash"/>.</item>
/// </list>
/// Console output goes to <see cref="Log"/> so fixtures can record it.
/// </summary>
public sealed class DdueExtensions(TextWriter log)
{
    public TextWriter Log { get; } = log;

    // This is used to generate GUID filenames (MD5 hashes in GUID form)
    private HashAlgorithm? md5;

    private readonly HashSet<string> filenames = new HashSet<string>();

    private static readonly Regex reInvalidChars = new Regex("[ :.`#<>*?|]");

    // Convert a member ID to a filename based on the given naming method
    public string GetFileName(string id, string namingMethod)
    {
        string memberName, newName;
        bool duplicate;
        int idx;

        if(namingMethod == "Guid")
        {
            // Create on first use to prevent issues if FIPS is enabled
            if(md5 == null)
                md5 = MD5.Create();

            byte[] input = Encoding.UTF8.GetBytes(id);
            byte[] output = md5.ComputeHash(input);
            Guid guid = new Guid(output);
            return guid.ToString();
        }

        memberName = id;

        // Remove parameters
        idx = memberName.IndexOf('(');

        if(idx != -1)
            memberName = memberName.Substring(0, idx);

        // Replace invalid filename characters with an underscore if member names are used as the filenames
        if(namingMethod == "MemberName")
            newName = memberName = reInvalidChars.Replace(memberName, "_");
        else
            newName = memberName;

        idx = 0;

        do
        {
            // Hash codes can be used to shorten extremely long type and member names
            if(namingMethod == "HashedMemberName")
                newName = String.Format(CultureInfo.InvariantCulture, "{0:X}", NetFxStringHash.Compute(newName));

            // Check for a duplicate (i.e. an overloaded member).  These will be made unique by adding a
            // counter to the end of the name.
            duplicate = filenames.Contains(newName);

            // VS2005/Hana style bug (probably fixed).  Overloads pages sometimes result in a duplicate
            // reflection file entry and we need to ignore it.
            if(duplicate)
                if(id.StartsWith("Overload:", StringComparison.Ordinal))
                    duplicate = false;
                else
                {
                    idx++;
                    newName = String.Format(CultureInfo.InvariantCulture, "{0}_{1}", memberName, idx);
                }

        } while(duplicate);

        // Log duplicates that had unique names created
        if(idx != 0)
            Log.WriteLine("    Unique name {0} generated for {1}", newName, id);

        filenames.Add(newName);

        return newName;
    }
}
