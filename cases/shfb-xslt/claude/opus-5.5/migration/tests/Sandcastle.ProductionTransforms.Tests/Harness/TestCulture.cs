using System.Globalization;
using System.Runtime.CompilerServices;

namespace Sandcastle.ProductionTransforms.Tests.Harness;

internal static class TestCulture
{
    /// <summary>The fixtures were generated under en-US (sorting is culture-sensitive, rule ENG-5), so tests use it too.</summary>
    [ModuleInitializer]
    internal static void Initialize() =>
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
}
