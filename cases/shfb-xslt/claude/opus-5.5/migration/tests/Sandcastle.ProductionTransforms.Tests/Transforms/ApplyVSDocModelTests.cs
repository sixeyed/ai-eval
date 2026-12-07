using Sandcastle.ProductionTransforms.Tests.Harness;

namespace Sandcastle.ProductionTransforms.Tests.Transforms;

public class ApplyVSDocModelTests
{
    public static TheoryData<string, string> Cases => FixtureCatalog.CasesFor(Stage.ApplyVSDocModel);

    [Theory]
    [MemberData(nameof(Cases))]
    public void DocModel_MatchesFixture(string fixture, string @case)
    {
        var c = FixtureCatalog.Get(fixture, @case);
        var actual = Run.ToCanonical(o => ProductionTransforms.Transforms.ApplyVSDocModel(
            ReflectionSource.FromFile(c.InputFor(Stage.ApplyVSDocModel)), o,
            ApplyVSDocModelOptions.FromXsltArguments(c.ArgsFor(Stage.ApplyVSDocModel))));

        XmlEquivalence.AssertEquivalent(XmlEquivalence.Canonicalize(c.ExpectedFor(Stage.ApplyVSDocModel)), actual, c.ToString());
    }
}

public class ApplyVSDocModelDeadBranchTests
{
    /// <summary>
    /// OT-7 and GSS-11 list branches that can't be reached: overloadTopics adds allInherited/parentTopicId
    /// only when no member is declared, but it has already skipped those sets (OT-4). GetSignatureSet's
    /// <c>local-name()='element'</c> branch runs with an api copy as the context. The port leaves both out.
    /// This test checks that no original-stylesheet output in any fixture contains what those branches would
    /// write. That includes the fixtures with all-inherited overload sets (basic: Widget.Run, eii: Sub).
    /// </summary>
    [Fact]
    [Rule("OT-7", "GSS-11")]
    public void DeadBranches_NeverAppearInOracleOutput()
    {
        var outputs = Directory.GetFiles(Paths.Fixtures, "reflection.ungrouped", SearchOption.AllDirectories);
        Assert.NotEmpty(outputs);

        foreach(var file in outputs)
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("allInherited=", text);
            Assert.DoesNotContain("parentTopicId=", text);
        }
    }
}

public class ApplyVSDocModelOptionsTests
{
    /// <summary>count &gt; number($derivedTypesLimit), for an integer count, as an int? limit.</summary>
    [Theory]
    [Rule("TT-2")]
    [InlineData("2", 2)]
    [InlineData("2.5", 2)]        // count > 2.5 ⇔ count > 2
    [InlineData("-0.5", -1)]      // count > -0.5 ⇔ count >= 0 ⇔ count > -1
    [InlineData(" 3 ", 3)]        // XPath number() trims whitespace
    [InlineData("99999999999999", int.MaxValue)]
    [InlineData("", null)]        // the stylesheet default: NaN, never
    [InlineData("abc", null)]
    [InlineData("1e3", null)]     // not XPath number syntax
    public void DerivedTypesLimit_KeepsXPathComparisonSemantics(string arg, int? expected) =>
        Assert.Equal(expected, ApplyVSDocModelOptions.FromXsltArguments(new Dictionary<string, string> { ["derivedTypesLimit"] = arg }).DerivedTypesLimit);
}
