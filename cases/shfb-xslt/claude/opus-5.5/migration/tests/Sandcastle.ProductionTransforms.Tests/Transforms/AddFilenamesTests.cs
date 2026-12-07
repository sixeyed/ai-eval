using System.Xml.Linq;
using Sandcastle.ProductionTransforms.AddFilenames;
using Sandcastle.ProductionTransforms.Tests.Harness;

namespace Sandcastle.ProductionTransforms.Tests.Transforms;

public class AddFilenamesTests
{
    public static TheoryData<string, string> Cases => FixtureCatalog.CasesFor(Stage.AddFilenames);

    private static (string Output, string Log) Transform(ReflectionSource input, AddFilenamesOptions options)
    {
        var log = new StringWriter();
        var output = Run.ToString(o => ProductionTransforms.Transforms.AddFilenames(input, o,
            new AddFilenamesOptions { NamingMethod = options.NamingMethod, Log = log }));
        return (output, log.ToString());
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Filenames_MatchesFixture(string fixture, string @case)
    {
        var c = FixtureCatalog.Get(fixture, @case);
        var (output, log) = Transform(ReflectionSource.FromFile(c.InputFor(Stage.AddFilenames)),
            AddFilenamesOptions.FromXsltArguments(c.ArgsFor(Stage.AddFilenames)));

        XmlEquivalence.AssertEquivalent(XmlEquivalence.Canonicalize(c.ExpectedFor(Stage.AddFilenames)),
            XmlEquivalence.CanonicalizeString(output), c.ToString());

        // The oracle recorded the script's console output; the messages and their order must match too (AF-11)
        Assert.Equal(File.ReadAllText(Path.Combine(c.CaseDir, "addfilenames.log")).ReplaceLineEndings(), log.ReplaceLineEndings());
    }

    [Fact]
    [Rule("AF-3", "AF-8", "ENG-3")]
    public void Options_FromXsltArguments_AreCaseSensitive()
    {
        static NamingMethod Parse(string? v) => AddFilenamesOptions.FromXsltArguments(
            v == null ? new Dictionary<string, string>() : new Dictionary<string, string> { ["namingMethod"] = v }).NamingMethod;

        Assert.Equal(NamingMethod.Guid, Parse(null));
        Assert.Equal(NamingMethod.Guid, Parse("Guid"));
        Assert.Equal(NamingMethod.MemberName, Parse("MemberName"));
        Assert.Equal(NamingMethod.HashedMemberName, Parse("HashedMemberName"));
        Assert.Equal(NamingMethod.Unrecognized, Parse("guid"));
        Assert.Equal(NamingMethod.Unrecognized, Parse(""));
        Assert.Equal(NamingMethod.Guid, AddFilenamesOptions.FromXsltArguments(
            new Dictionary<string, string> { ["NamingMethod"] = "MemberName" }).NamingMethod);
    }

    [Fact]
    [Rule("AF-4")]
    public void Guid_IsMd5OfUtf8Id_NotDeduplicated()
    {
        var gen = new FileNameGenerator(NamingMethod.Guid, TextWriter.Null);

        // Value from the oracle's output for T:A.B in fixtures/af-names (reflection.xml)
        var expected = XDocument.Load(Path.Combine(Paths.Fixtures, "af-names", "reflection.xml"))
            .Descendants("api").First(a => (string?)a.Attribute("id") == "T:A.B").Element("file")!.Attribute("name")!.Value;

        Assert.Equal(expected, gen.GetFileName("T:A.B"));
        Assert.Equal(expected, gen.GetFileName("T:A.B"));
    }

    [Theory]
    [InlineData(NamingMethod.MemberName, new[] { "M:A.B(System.Int32)", "M:A.B(System.String)", "M:A.B_1", "Overload:A.B", "Overload:A.B" },
        new[] { "M_A_B", "M_A_B_1", "M_A_B_1_1", "Overload_A_B", "Overload_A_B" })]
    [InlineData(NamingMethod.Unrecognized, new[] { "M:A.B(x)", "M:A.B(y)", "E:A.B<T>*" },
        new[] { "M:A.B", "M:A.B_1", "E:A.B<T>*" })]
    [Rule("AF-5", "AF-6", "AF-8", "AF-9", "AF-10", "AF-13")]
    public void MemberNames_AreTruncatedReplacedAndDeduplicatedInOrder(NamingMethod method, string[] ids, string[] expected)
    {
        var gen = new FileNameGenerator(method, TextWriter.Null);
        Assert.Equal(expected, ids.Select(gen.GetFileName));
    }

    [Fact]
    [Rule("AF-7", "AF-9")]
    public void Hashed_SuffixesTheMemberNameThenHashesAgain()
    {
        var gen = new FileNameGenerator(NamingMethod.HashedMemberName, TextWriter.Null);
        string first = gen.GetFileName("M:A.B(int)");
        string second = gen.GetFileName("M:A.B(string)");

        Assert.Equal(NetFxStringHash.Compute("M:A.B").ToString("X"), first);
        Assert.Equal(NetFxStringHash.Compute("M:A.B_1").ToString("X"), second);
    }

    [Fact]
    [Rule("AF-7")]
    public void NetFxStringHash_KnownValues()
    {
        // GAP: these can't be checked against .NET Framework 4.7.2 here. The empty-string value matches the
        // commonly cited 64-bit .NET Framework result (371857150); it's quoted from memory, not verified.
        Assert.Equal(371857150, NetFxStringHash.Compute(""));

        // An embedded NUL ends the hash, as it does in the Framework's null-terminated walk
        Assert.Equal(NetFxStringHash.Compute("ab"), NetFxStringHash.Compute("ab\0cd"));
        Assert.NotEqual(NetFxStringHash.Compute("ab"), NetFxStringHash.Compute("ba"));
    }

    [Fact]
    [Rule("AF-11")]
    public void Duplicates_AreLoggedWithTheScriptsMessage()
    {
        var log = new StringWriter();
        var gen = new FileNameGenerator(NamingMethod.MemberName, log);
        gen.GetFileName("T:A.B");
        gen.GetFileName("T:A.B");
        gen.GetFileName("Overload:A.B");
        gen.GetFileName("Overload:A.B");

        Assert.Equal("    Unique name T_A_B_1 generated for T:A.B" + Environment.NewLine, log.ToString());
    }

    [Fact]
    [Rule("AF-12")]
    public void TwoRuns_ProduceIdenticalOutput_StateIsPerRun()
    {
        var input = ReflectionSource.FromFile(Path.Combine(Paths.Fixtures, "af-names", "reflection.nofilenames"));
        var options = new AddFilenamesOptions { NamingMethod = NamingMethod.MemberName };

        var first = Transform(input, options);
        var second = Transform(input, options);

        Assert.Equal(first.Output, second.Output);
        Assert.Equal(first.Log, second.Log);
    }

    [Fact]
    [Rule("AF-1", "AF-2", "AF-14")]
    public void CopiesRootAttributesAssembliesAndElementChildrenOnly()
    {
        var xml = """
            <reflection a="1"><other/><assemblies><assembly name="X"/></assemblies>
              <apis count="2"><api id="T:X" b="2">text<apidata name="X"/><!-- c --></api><notapi/></apis>
            </reflection>
            """;
        var (output, _) = Transform(ReflectionSource.FromString(xml), new AddFilenamesOptions { NamingMethod = NamingMethod.MemberName });

        XmlEquivalence.AssertEquivalent(XmlEquivalence.CanonicalizeString(
            """<reflection xmlns:msxsl="urn:schemas-microsoft-com:xslt" xmlns:ddue="urn:ddue-extensions" a="1"><assemblies><assembly name="X"/></assemblies><apis><api id="T:X" b="2"><apidata name="X"/><file name="T_X"/></api></apis></reflection>"""),
            XmlEquivalence.CanonicalizeString(output), "inline");
    }

    [Fact]
    [Rule("AF-1")]
    public void NonReflectionRoot_GivesEmptyApis()
    {
        var (output, _) = Transform(ReflectionSource.FromString("<other><apis><api id='x'/></apis></other>"), new AddFilenamesOptions());
        Assert.Equal(XmlEquivalence.CanonicalizeString("<reflection xmlns:msxsl='urn:schemas-microsoft-com:xslt' xmlns:ddue='urn:ddue-extensions'><apis/></reflection>"), XmlEquivalence.CanonicalizeString(output));
    }

    [Fact]
    public void AssembliesAfterApis_IsRejectedRatherThanMisordered()
    {
        var xml = "<reflection><apis><api id='x'/></apis><assemblies/></reflection>";
        Assert.Throws<InvalidDataException>(() => Transform(ReflectionSource.FromString(xml), new AddFilenamesOptions()));
    }
}
