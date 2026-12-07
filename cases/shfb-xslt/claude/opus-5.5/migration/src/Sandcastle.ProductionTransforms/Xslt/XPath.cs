using System.Globalization;

namespace Sandcastle.ProductionTransforms.Xslt;

/// <summary>
/// XPath 1.0 value semantics, as XslCompiledTransform implements them, for the few functions and operators
/// the production stylesheets use. Keeping them in one place lets the transforms read like the templates they
/// replace. For example, <c>substring($name, 1, $leftLength)</c> becomes <c>XPath.Substring(name, 1, leftLength)</c>,
/// with XPath's rounding and NaN rules rather than .NET's.
/// </summary>
/// <remarks>Strings are measured in UTF-16 code units, as XslCompiledTransform does (it doesn't count code points).</remarks>
internal static class XPath
{
    /// <summary>XPath <c>number(string)</c>: optional whitespace, optional minus, digits with an optional
    /// decimal point. No exponent, no leading plus. Anything else is NaN.</summary>
    public static double Number(string? value)
    {
        if(value == null)
            return double.NaN;

        var s = value.AsSpan().Trim(" \t\r\n");
        int i = 0;

        if(i < s.Length && s[i] == '-')
            i++;

        int digits = 0;

        while(i < s.Length && char.IsAsciiDigit(s[i])) { i++; digits++; }

        if(i < s.Length && s[i] == '.')
        {
            i++;

            while(i < s.Length && char.IsAsciiDigit(s[i])) { i++; digits++; }
        }

        if(digits == 0 || i != s.Length)
            return double.NaN;

        return double.Parse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
    }

    /// <summary>XPath <c>round()</c>: the closest integer, with halves rounded towards positive infinity.</summary>
    public static double Round(double value) =>
        double.IsNaN(value) || double.IsInfinity(value) ? value : Math.Floor(value + 0.5);

    /// <summary>XPath <c>substring(s, start)</c>.</summary>
    public static string Substring(string s, double start) => Substring(s, start, double.PositiveInfinity);

    /// <summary>XPath <c>substring(s, start, length)</c>: the characters at 1-based positions <c>p</c> with
    /// <c>round(start) &lt;= p &lt; round(start) + round(length)</c>.</summary>
    public static string Substring(string s, double start, double length)
    {
        double first = Round(start);
        double end = first + Round(length);   // NaN when either is NaN, or for -Infinity + Infinity

        if(double.IsNaN(first) || double.IsNaN(end))
            return String.Empty;

        double from = Math.Max(first, 1);
        double to = Math.Min(end, s.Length + 1);

        return to <= from ? String.Empty : s.Substring((int)from - 1, (int)(to - from));
    }

    /// <summary>XPath <c>substring-before()</c>: empty when the pattern isn't found.</summary>
    public static string SubstringBefore(string s, string pattern)
    {
        int idx = s.IndexOf(pattern, StringComparison.Ordinal);
        return idx < 0 ? String.Empty : s[..idx];
    }

    /// <summary>XPath <c>substring-after()</c>: empty when the pattern isn't found. Uses the first occurrence.</summary>
    public static string SubstringAfter(string s, string pattern)
    {
        int idx = s.IndexOf(pattern, StringComparison.Ordinal);
        return idx < 0 ? String.Empty : s[(idx + pattern.Length)..];
    }

    /// <summary>XPath <c>contains()</c> (ordinal).</summary>
    public static bool Contains(string s, string pattern) => s.Contains(pattern, StringComparison.Ordinal);

    /// <summary>XPath <c>starts-with()</c> (ordinal).</summary>
    public static bool StartsWith(string s, string pattern) => s.StartsWith(pattern, StringComparison.Ordinal);

    /// <summary>XPath <c>normalize-space()</c>: trims XML whitespace and collapses internal runs to one space.</summary>
    public static string NormalizeSpace(string? s) =>
        s == null ? String.Empty : String.Join(' ', s.Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries));

    /// <summary>XPath <c>translate()</c>.</summary>
    public static string Translate(string s, string from, string to)
    {
        var sb = new System.Text.StringBuilder(s.Length);

        foreach(char c in s)
        {
            int idx = from.IndexOf(c);

            if(idx < 0)
                sb.Append(c);
            else if(idx < to.Length)
                sb.Append(to[idx]);
        }

        return sb.ToString();
    }

    /// <summary>The <c>ms:string-compare(a, b)</c> extension function: a culture-sensitive comparison in the
    /// current culture, normalised to -1, 0 or 1.</summary>
    public static int StringCompare(string a, string b) =>
        Math.Sign(CultureInfo.CurrentCulture.CompareInfo.Compare(a, b, CompareOptions.None));

    /// <summary>XPath numeric <c>&gt;</c>: false when either side is NaN.</summary>
    public static bool GreaterThan(double a, double b) => a > b;

    /// <summary>XPath numeric <c>&gt;=</c>: false when either side is NaN.</summary>
    public static bool GreaterThanOrEqual(double a, double b) => a >= b;
}
