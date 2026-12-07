namespace Sandcastle.ProductionTransforms.Tests.Harness;

public class XmlEquivalenceTests
{
    [Fact]
    public void Equivalent_WhenOnlyAttributeOrderAndWhitespaceDiffer()
    {
        var a = XmlEquivalence.CanonicalizeString("<r><api id=\"A\" x=\"1\"/>\n  <api id=\"B\"/></r>");
        var b = XmlEquivalence.CanonicalizeString("<?xml version=\"1.0\"?><r><api x=\"1\" id=\"A\"/><api id=\"B\"></api></r>");

        XmlEquivalence.AssertEquivalent(a, b, "test");
    }

    [Fact]
    public void NotEquivalent_WhenElementOrderDiffers()
    {
        var a = XmlEquivalence.CanonicalizeString("<r><api id=\"A\"/><api id=\"B\"/></r>");
        var b = XmlEquivalence.CanonicalizeString("<r><api id=\"B\"/><api id=\"A\"/></r>");

        var ex = Assert.ThrowsAny<Exception>(() => XmlEquivalence.AssertEquivalent(a, b, "test"));
        Assert.Contains("api id=\"A\"", ex.Message);
    }

    [Fact]
    public void NotEquivalent_WhenTextDiffers()
    {
        var a = XmlEquivalence.CanonicalizeString("<r><v>1</v></r>");
        var b = XmlEquivalence.CanonicalizeString("<r><v>2</v></r>");

        Assert.ThrowsAny<Exception>(() => XmlEquivalence.AssertEquivalent(a, b, "test"));
    }
}
