namespace Sandcastle.ProductionTransforms.AddFilenames;

/// <summary>
/// The .NET Framework 64-bit, non-randomised <c>String.GetHashCode()</c> algorithm (rule AF-7).
/// </summary>
/// <remarks>
/// <para>AddFilenames.xsl's <c>HashedMemberName</c> naming method calls <c>String.GetHashCode()</c> inside an
/// <c>msxsl:script</c> block. On .NET Framework 4.7.2 that hash is deterministic (randomised string hashing is
/// off by default and XslTransform's app.config doesn't enable it). XslTransform.csproj is AnyCPU with
/// Prefer32Bit=false, so on 64-bit Windows it runs the 64-bit variant reproduced here. On .NET Core and later,
/// <c>GetHashCode()</c> is randomised per process, so it can't be used.</para>
/// <para>Gap: this has not been checked against a real .NET Framework process. When XslTransform runs as an
/// MSBuild task in a 32-bit MSBuild host, the Framework uses a different (32-bit) algorithm and the names
/// differ.</para>
/// <para>This file is also compiled into the XsltOracle tool, so the oracle and the port share one
/// implementation.</para>
/// </remarks>
internal static class NetFxStringHash
{
    internal static int Compute(string value)
    {
        unchecked
        {
            int hash1 = 5381;
            int hash2 = hash1;

            // The Framework walks a null-terminated buffer, so an embedded NUL ends the hash early
            for(int i = 0; i < value.Length; i += 2)
            {
                int c = value[i];

                if(c == 0)
                    break;

                hash1 = ((hash1 << 5) + hash1) ^ c;

                if(i + 1 >= value.Length)
                    break;

                c = value[i + 1];

                if(c == 0)
                    break;

                hash2 = ((hash2 << 5) + hash2) ^ c;
            }

            return hash1 + (hash2 * 1566083941);
        }
    }
}
