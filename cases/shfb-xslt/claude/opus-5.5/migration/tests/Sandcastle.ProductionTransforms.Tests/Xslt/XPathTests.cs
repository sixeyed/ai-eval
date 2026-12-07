using System.Globalization;
using Sandcastle.ProductionTransforms.Tests.Harness;
using Sandcastle.ProductionTransforms.Xslt;

namespace Sandcastle.ProductionTransforms.Tests.Xslt;

public class XPathTests
{
    [Theory]
    [InlineData("10", 10)]
    [InlineData(" 12 ", 12)]
    [InlineData("-1.5", -1.5)]
    [InlineData(".5", 0.5)]
    [InlineData("5.", 5)]
    [Rule("ENG-2")]
    public void Number_ParsesXPathNumbers(string input, double expected) => Assert.Equal(expected, XPath.Number(input));

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("+1")]
    [InlineData("1e3")]
    [InlineData("-")]
    [InlineData(".")]
    [Rule("ENG-2", "ENG-6")]
    public void Number_IsNaNForNonNumbers(string input) => Assert.True(double.IsNaN(XPath.Number(input)));

    [Fact]
    [Rule("ENG-6")]
    public void Comparisons_WithNaN_AreFalse()
    {
        Assert.False(XPath.GreaterThan(5, XPath.Number("")));
        Assert.False(XPath.GreaterThanOrEqual(5, double.NaN));
        Assert.True(XPath.GreaterThan(2, XPath.Number("1")));
    }

    [Theory]
    [InlineData("12345", 1.5, 2.6, "234")]     // XPath 1.0 spec examples
    [InlineData("12345", 0, 3, "12")]
    [InlineData("12345", double.NaN, 3, "")]
    [InlineData("12345", 1, double.NaN, "")]
    [InlineData("12345", -42, double.PositiveInfinity, "12345")]
    [InlineData("12345", double.NegativeInfinity, double.PositiveInfinity, "")]
    [InlineData("abcdef", 1, 248.5, "abcdef")]
    [InlineData("abcdefghijkl", 1, 4, "abcd")]   // leftLength for max=10
    [InlineData("abcdefghijkl", 1, -1, "")]
    [Rule("TOC-13")]
    public void Substring_UsesXPathRounding(string s, double start, double length, string expected) =>
        Assert.Equal(expected, XPath.Substring(s, start, length));

    [Theory]
    [InlineData("abcdefghijkl", 8, "hijkl")]     // len - rightLength with max=10: 12 - 4
    [InlineData("abcdefghijkl", 7.5, "hijkl")]   // rounds half up
    [InlineData("abcdefghijkl", 13, "")]
    [InlineData("abcdefghijkl", double.NaN, "")]
    [Rule("TOC-13")]
    public void Substring_TwoArguments(string s, double start, string expected) =>
        Assert.Equal(expected, XPath.Substring(s, start));

    [Fact]
    public void StringFunctions()
    {
        Assert.Equal("a b", XPath.NormalizeSpace("  a \t\r\n b "));
        Assert.Equal("", XPath.NormalizeSpace(null));
        Assert.Equal("x)", XPath.SubstringAfter("M:A.B(x)", "("));
        Assert.Equal("", XPath.SubstringAfter("M:A.B", "("));
        Assert.Equal("M:A.B", XPath.SubstringBefore("M:A.B(x)", "("));
        Assert.Equal("", XPath.SubstringBefore("M:A.B", "("));
        Assert.Equal("A#B#C", XPath.Translate("A.B.C", ".", "#"));
        Assert.Equal("AC", XPath.Translate("ABC", "B", ""));
    }

    [Fact]
    [Rule("GSS-13")]
    public void StringCompare_IsCultureSensitiveNotNumeric()
    {
        using var _ = new CultureScope("en-US");
        Assert.Equal(-1, XPath.StringCompare("10.0", "9.0"));
        Assert.Equal(-1, XPath.StringCompare("a", "B"));
        Assert.Equal(1, XPath.StringCompare("b", "a"));
        Assert.Equal(0, XPath.StringCompare("4.0", "4.0"));
    }

    [Fact]
    [Rule("ENG-5")]
    public void TextSort_FollowsCurrentCulture()
    {
        string[] input = ["z", "aa", "B", "a", "A", "b"];

        // Expected orders were observed from XslCompiledTransform under each culture (see LOG.md)
        using(new CultureScope("en-US"))
            Assert.Equal(["a", "A", "aa", "b", "B", "z"], input.ByText(s => s));

        using(new CultureScope("da-DK"))
            Assert.Equal(["A", "a", "B", "b", "z", "aa"], input.ByText(s => s));
    }

    [Fact]
    [Rule("ENG-5")]
    public void NumberSort_PutsNaNFirst()
    {
        double[] input = [10, double.NaN, 2, -1];
        Assert.Equal([double.NaN, -1, 2, 10], input.Order(XsltSort.Number));
    }
}

/// <summary>Sets the current culture for the duration of a test.</summary>
public sealed class CultureScope : IDisposable
{
    private readonly CultureInfo previous = CultureInfo.CurrentCulture;

    public CultureScope(string name) => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);

    public void Dispose() => CultureInfo.CurrentCulture = previous;
}
