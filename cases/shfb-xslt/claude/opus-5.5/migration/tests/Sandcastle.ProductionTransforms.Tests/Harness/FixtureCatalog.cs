using System.Text.Json;

namespace Sandcastle.ProductionTransforms.Tests.Harness;

/// <summary>The pipeline stages in order, with the file each one reads and writes.</summary>
public enum Stage { ApplyVSDocModel, AddFilenames, ReflectionToManifest, CreateVSToc }

/// <summary>
/// One parameter combination of one fixture. Layout of <c>fixtures/&lt;name&gt;/</c>:
/// <list type="bullet">
/// <item><c>params.json</c>: <c>{ "description", "start", "rules": [ids], "cases": [ { "name", "args": { "&lt;Stage&gt;": { "param": "value" } } } ] }</c></item>
/// <item>The input of the <c>start</c> stage (default ApplyVSDocModel) at the fixture root.</item>
/// <item>Expected outputs for case <c>default</c> at the fixture root; for any other case in <c>cases/&lt;name&gt;/</c>.</item>
/// </list>
/// </summary>
public sealed record FixtureCase(string Fixture, string Case, string FixtureDir, Stage Start,
    IReadOnlyDictionary<Stage, IReadOnlyDictionary<string, string>> Args)
{
    public static string InputFileName(Stage s) => s switch
    {
        Stage.ApplyVSDocModel => "reflection.org",
        Stage.AddFilenames => "reflection.nofilenames",
        _ => "reflection.xml",
    };

    public static string OutputFileName(Stage s) => s switch
    {
        Stage.ApplyVSDocModel => "reflection.ungrouped",
        Stage.AddFilenames => "reflection.xml",
        Stage.ReflectionToManifest => "manifest.xml",
        _ => "toc.xml",
    };

    public string CaseDir => Case == "default" ? FixtureDir : Path.Combine(FixtureDir, "cases", Case);

    /// <summary>The start stage reads its input from the fixture root; later stages read the previous expected output.</summary>
    public string InputFor(Stage s) => s == Start ? Path.Combine(FixtureDir, InputFileName(s)) :
        s == Stage.AddFilenames ? Path.Combine(CaseDir, "reflection.nofilenames") : Path.Combine(CaseDir, InputFileName(s));

    public string ExpectedFor(Stage s) => Path.Combine(CaseDir, OutputFileName(s));

    public IReadOnlyDictionary<string, string> ArgsFor(Stage s) =>
        Args.TryGetValue(s, out var a) ? a : new Dictionary<string, string>();

    public bool Runs(Stage s) => s >= Start;

    public override string ToString() => $"{Fixture}/{Case}";
}

public static class FixtureCatalog
{
    private sealed record ParamsFile(string? Description, string? Start, List<string>? Rules, List<CaseEntry>? Cases);

    private sealed record CaseEntry(string Name, Dictionary<string, Dictionary<string, string>>? Args);

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static IEnumerable<FixtureCase> All()
    {
        if(!Directory.Exists(Paths.Fixtures))
            yield break;

        foreach(var dir in Directory.GetDirectories(Paths.Fixtures).Order(StringComparer.Ordinal))
        {
            var pf = Load(dir);
            var start = Enum.Parse<Stage>(pf.Start ?? nameof(Stage.ApplyVSDocModel));

            foreach(var c in pf.Cases ?? [new CaseEntry("default", null)])
            {
                var args = (c.Args ?? []).ToDictionary(kv => Enum.Parse<Stage>(kv.Key),
                    kv => (IReadOnlyDictionary<string, string>)kv.Value);

                yield return new FixtureCase(Path.GetFileName(dir), c.Name, dir, start, args);
            }
        }
    }

    public static IEnumerable<string> RulesClaimedByFixtures() =>
        Directory.Exists(Paths.Fixtures) ? Directory.GetDirectories(Paths.Fixtures).SelectMany(d => Load(d).Rules ?? []) : [];

    public static FixtureCase Get(string fixture, string @case) =>
        All().Single(c => c.Fixture == fixture && c.Case == @case);

    /// <summary>xUnit member data: (fixture, case) pairs for every case that runs the given stage.</summary>
    public static TheoryData<string, string> CasesFor(Stage stage)
    {
        var data = new TheoryData<string, string>();

        foreach(var c in All().Where(c => c.Runs(stage)))
            data.Add(c.Fixture, c.Case);

        return data;
    }

    private static ParamsFile Load(string dir) =>
        JsonSerializer.Deserialize<ParamsFile>(File.ReadAllText(Path.Combine(dir, "params.json")), JsonOptions)
            ?? throw new InvalidDataException("Empty params.json in " + dir);
}
