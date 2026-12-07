using Sandcastle.ProductionTransforms.Tests.Harness;

namespace Sandcastle.ProductionTransforms.Tests.Transforms;

public class CreateVSTocTests
{
    public static TheoryData<string, string> Cases => FixtureCatalog.CasesFor(Stage.CreateVSToc);

    private static string Toc(string xml, CreateVSTocOptions? options = null) =>
        XmlEquivalence.CanonicalizeString(Run.ToString(o =>
            ProductionTransforms.Transforms.CreateVSToc(ReflectionSource.FromString(xml), o, options ?? new CreateVSTocOptions())));

    [Theory]
    [MemberData(nameof(Cases))]
    public void Toc_MatchesFixture(string fixture, string @case)
    {
        var c = FixtureCatalog.Get(fixture, @case);
        var actual = Run.ToCanonical(o => ProductionTransforms.Transforms.CreateVSToc(
            ReflectionSource.FromFile(c.InputFor(Stage.CreateVSToc)), o, CreateVSTocOptions.FromXsltArguments(c.ArgsFor(Stage.CreateVSToc))));

        XmlEquivalence.AssertEquivalent(XmlEquivalence.Canonicalize(c.ExpectedFor(Stage.CreateVSToc)), actual, c.ToString());
    }

    [Fact]
    [Rule("TOC-1", "TOC-2", "ENG-2")]
    public void Options_FromXsltArguments()
    {
        var none = CreateVSTocOptions.FromXsltArguments(new Dictionary<string, string>());
        Assert.Equal("", none.ProjectName);
        Assert.Equal(499, none.MaxProjectNameLength);

        var some = CreateVSTocOptions.FromXsltArguments(new Dictionary<string, string> { ["projectName"] = "P", ["maxProjectNameLength"] = " 12 " });
        Assert.Equal("P", some.ProjectName);
        Assert.Equal(12, some.MaxProjectNameLength);

        Assert.True(double.IsNaN(CreateVSTocOptions.FromXsltArguments(new Dictionary<string, string> { ["maxProjectNameLength"] = "abc" }).MaxProjectNameLength));
    }

    // Expected values were observed in the oracle output for fixtures/toc-namespaces (cases max0, max10, max11, max12)
    [Theory]
    [InlineData(10, "", "AAAAAAAAAAAA", "AAAA_AAAAA")]
    [InlineData(10, "", "Zeta.Very.Long.Assembly.Name.For.Shortening", "Zeta_ening")]
    [InlineData(11, "P", "AAAAAAAAAAAA", "P_AAA_AAAAA")]
    [InlineData(11, "P", "Zeta.Very.Long.Assembly.Name.For.Shortening", "P_Zet_ening")]
    [InlineData(12, "", "AAAAAAAAAAAA", "AAAAA_AAAAAA")]   // length == max is still rewritten (quirk)
    [InlineData(0, "", "AB", "_")]
    [InlineData(double.NaN, "", "AAAAAAAAAAAA", "AAAAAAAAAAAA")]
    [InlineData(499, "P", "Short", "P_Short")]
    [Rule("TOC-1", "TOC-13", "TOC-14")]
    public void ComponentName_IsShortenedWithXPathRounding(double max, string project, string assembly, string expected)
    {
        var xml = $"""
            <reflection><apis>
              <api id="T:X"><topicdata group="api"/><apidata name="X" group="type" subgroup="class"/>
                <containers><library assembly="{assembly}"/></containers><file name="f"/></api>
            </apis></reflection>
            """;
        var toc = Toc(xml, new CreateVSTocOptions { ProjectName = project, MaxProjectNameLength = max });

        Assert.Contains($"project=\"{expected}\"", toc);
    }

    [Fact]
    [Rule("TOC-3", "TOC-4", "TOC-5", "TOC-6", "TOC-7", "TOC-8")]
    public void RootSelection_FollowsChoosePriority()
    {
        static string Api(string id, string? apiGroup, string? topicGroup) =>
            $"<api id='{id}'>{(topicGroup == null ? "" : $"<topicdata group='{topicGroup}'/>")}{(apiGroup == null ? "" : $"<apidata name='{id}' group='{apiGroup}'/>")}</api>";

        string Root(params string[] apis) => Toc("<reflection><apis>" + string.Concat(apis) + "</apis></reflection>");

        // member only -> member topics
        Assert.Contains("id=\"M\"", Root(Api("M", "member", "api")));
        // type without topicdata api beats members but selects nothing
        Assert.Equal(XmlEquivalence.CanonicalizeString("<topics/>"), Root(Api("T", "type", "list"), Api("M", "member", "api")));
        // namespace beats type
        Assert.DoesNotContain("id=\"T\"", Root(Api("T", "type", "api"), Api("N", "namespace", "api")));
        // rootGroup beats namespace (and emits no topic of its own)
        Assert.DoesNotContain("id=\"G\"", Root(Api("N", "namespace", "api"), Api("G", null, "rootGroup")));
        // topicdata root beats rootGroup
        Assert.Contains("id=\"R\"", Root(Api("G", null, "rootGroup"), Api("R", null, "root")));
        // apidata root beats topicdata root
        var both = Root(Api("R1", null, "root"), Api("R2", "root", "api"));
        Assert.Contains("id=\"R2\"", both);
        Assert.DoesNotContain("id=\"R1\"", both);
    }
}
