using System.Globalization;

namespace Sandcastle.ProductionTransforms.Xslt;

/// <summary>
/// <c>xsl:sort</c> as XslCompiledTransform performs it when no <c>lang</c> or <c>case-order</c> is given (rule ENG-5).
/// </summary>
/// <remarks>
/// <para>Text keys use the current culture's comparison with no options. A probe of XslCompiledTransform under
/// en-US and da-DK confirmed this: Danish puts <c>aa</c> after <c>z</c>, and the case order follows the culture.</para>
/// <para>Number keys put NaN first, then ascending values.</para>
/// <para>The sort is stable, so ties keep their input (document) order. LINQ's <c>OrderBy</c> is stable.</para>
/// </remarks>
internal static class XsltSort
{
    public static IComparer<string> Text => Comparer<string>.Create((a, b) =>
        CultureInfo.CurrentCulture.CompareInfo.Compare(a, b, CompareOptions.None));

    public static IComparer<double> Number => Comparer<double>.Create((a, b) =>
        double.IsNaN(a) ? (double.IsNaN(b) ? 0 : -1) : double.IsNaN(b) ? 1 : a.CompareTo(b));

    /// <summary>Stable sort by a text key (<c>&lt;xsl:sort select="..."/&gt;</c>).</summary>
    public static IEnumerable<T> ByText<T>(this IEnumerable<T> source, Func<T, string> key) =>
        source.OrderBy(key, Text);
}
