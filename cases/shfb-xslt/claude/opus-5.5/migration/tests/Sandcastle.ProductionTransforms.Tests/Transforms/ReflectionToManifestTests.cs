using System.Text;
using Sandcastle.ProductionTransforms.Tests.Harness;

namespace Sandcastle.ProductionTransforms.Tests.Transforms;

public class ReflectionToManifestTests
{
    public static TheoryData<string, string> Cases => FixtureCatalog.CasesFor(Stage.ReflectionToManifest);

    [Theory]
    [MemberData(nameof(Cases))]
    public void Manifest_MatchesFixture(string fixture, string @case)
    {
        var c = FixtureCatalog.Get(fixture, @case);
        var actual = Run.ToCanonical(o => ProductionTransforms.Transforms.ReflectionToManifest(
            ReflectionSource.FromFile(c.InputFor(Stage.ReflectionToManifest)), o));

        XmlEquivalence.AssertEquivalent(XmlEquivalence.Canonicalize(c.ExpectedFor(Stage.ReflectionToManifest)), actual, c.ToString());
    }

    [Fact]
    [Rule("RTM-1", "RTM-2", "RTM-3", "RTM-4")]
    public void Manifest_SkipsNotopicApis_KeepsDocumentOrder()
    {
        var xml = """
            <reflection><apis>
              <api id="B"><topicdata group="api"/></api>
              <api id="A"><topicdata notopic=""/></api>
              <api id="C"><topicdata notopic="false"/></api>
              <api><apidata/></api>
              <api id="D"/>
            </apis></reflection>
            """;

        var actual = Run.ToString(o => ProductionTransforms.Transforms.ReflectionToManifest(ReflectionSource.FromString(xml), o));

        XmlEquivalence.AssertEquivalent(XmlEquivalence.CanonicalizeString(
            """<topics><topic id="B" type="API"/><topic id="" type="API"/><topic id="D" type="API"/></topics>"""),
            XmlEquivalence.CanonicalizeString(actual), "inline");
    }

    [Theory]
    [InlineData("<reflection/>")]
    [InlineData("<other><apis><api id='X'/></apis></other>")]
    [InlineData("<reflection xmlns='urn:x'><apis><api id='X'/></apis></reflection>")]
    [Rule("RTM-1")]
    public void Manifest_EmptyWhenNothingMatches(string xml)
    {
        var actual = Run.ToString(o => ProductionTransforms.Transforms.ReflectionToManifest(ReflectionSource.FromString(xml), o));
        Assert.Equal(XmlEquivalence.CanonicalizeString("<topics/>"), XmlEquivalence.CanonicalizeString(actual));
    }
}

/// <summary>Helpers for running a transform into memory.</summary>
public static class Run
{
    public static string ToString(Action<Stream> transform)
    {
        using var ms = new MemoryStream();
        transform(ms);
        return Encoding.UTF8.GetString(ms.ToArray()).TrimStart('﻿');
    }

    public static string ToCanonical(Action<Stream> transform)
    {
        using var ms = new MemoryStream();
        transform(ms);
        ms.Position = 0;
        return XmlEquivalence.Canonicalize(ms);
    }
}
