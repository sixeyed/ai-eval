using Sandcastle.ProductionTransforms.Tests.Harness;

namespace Sandcastle.ProductionTransforms.Tests.Cli;

/// <summary>Runs the console tool in-process, the way SHFB's build would call it, and checks every file it writes.</summary>
public class PipelineTests
{
    public static TheoryData<string, string> Cases => FixtureCatalog.CasesFor(Stage.ApplyVSDocModel);

    private static string[] ArgsFor(FixtureCase c, params Stage[] stages) =>
        [.. stages.SelectMany(s => c.ArgsFor(s)).SelectMany(kv => new[] { "--arg", kv.Key + "=" + kv.Value })];

    [Theory]
    [MemberData(nameof(Cases))]
    public void Pipeline_MatchesFixture(string fixture, string @case)
    {
        var c = FixtureCatalog.Get(fixture, @case);
        string outDir = Directory.CreateTempSubdirectory("pt-").FullName;

        int exit = ProductionTransform.Program.Run(
            ["pipeline", c.InputFor(Stage.ApplyVSDocModel), "--out", outDir,
             .. ArgsFor(c, Stage.ApplyVSDocModel, Stage.AddFilenames, Stage.CreateVSToc)],
            TextWriter.Null, TextWriter.Null);

        Assert.Equal(0, exit);

        foreach(var file in new[] { "reflection.ungrouped", "reflection.nofilenames", "reflection.xml", "manifest.xml", "toc.xml" })
            XmlEquivalence.AssertEquivalentFiles(Path.Combine(c.CaseDir, file), Path.Combine(outDir, file));
    }

    public static TheoryData<string, string, string> SingleCases()
    {
        var data = new TheoryData<string, string, string>();

        foreach(var c in FixtureCatalog.All())
            foreach(var stage in Enum.GetValues<Stage>().Where(c.Runs))
                data.Add(c.Fixture, c.Case, stage.ToString());

        return data;
    }

    [Theory]
    [MemberData(nameof(SingleCases))]
    public void SingleTransform_MatchesFixture(string fixture, string @case, string stageName)
    {
        var c = FixtureCatalog.Get(fixture, @case);
        var stage = Enum.Parse<Stage>(stageName);
        string output = Path.Combine(Directory.CreateTempSubdirectory("pt-").FullName, "out.xml");

        int exit = ProductionTransform.Program.Run([stageName, c.InputFor(stage), "--out", output, .. ArgsFor(c, stage)],
            TextWriter.Null, TextWriter.Null);

        Assert.Equal(0, exit);
        XmlEquivalence.AssertEquivalentFiles(c.ExpectedFor(stage), output);
    }
}
