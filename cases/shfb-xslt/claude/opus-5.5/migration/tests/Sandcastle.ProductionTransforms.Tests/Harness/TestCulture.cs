using System.Globalization;
using System.Runtime.CompilerServices;

namespace Sandcastle.ProductionTransforms.Tests.Harness;

internal static class TestCulture
{
    /// <summary>The fixtures were generated under en-US (sorting is culture-sensitive, rule ENG-5), so tests use it too.</summary>
    [ModuleInitializer]
    internal static void Initialize()
    {
        try
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        }
        catch(CultureNotFoundException ex)
        {
            throw new InvalidOperationException("The tests need ICU culture data, because xsl:sort and ms:string-compare " +
                "are culture-sensitive. This runtime is in globalization-invariant mode " +
                "(DOTNET_SYSTEM_GLOBALIZATION_INVARIANT is set, or ICU isn't installed).", ex);
        }
    }
}
