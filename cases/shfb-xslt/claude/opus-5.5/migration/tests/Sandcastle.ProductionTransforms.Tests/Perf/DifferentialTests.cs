using Sandcastle.ProductionTransforms.Tests.Harness;

namespace Sandcastle.ProductionTransforms.Tests.Perf;

/// <summary>
/// Runs the whole chain twice on generated reflection data: once with the original stylesheets
/// (XsltOracle, in-process) and once with the console tool's pipeline. All five outputs must match after
/// C14N. The hand-built fixtures pin individual rules; this checks the port at the scale and shape of real
/// data, including types that list many inherited members. The default size is small, so it runs in
/// <c>dotnet test</c>. Set <c>PT_DIFF_MB</c> for larger inputs.
/// </summary>
[Trait("Category", "Differential")]
public class DifferentialTests
{
    [Theory]
    [InlineData(0, "MemberName")]
    [InlineData(150, "HashedMemberName")]
    [InlineData(150, "Guid")]
    public void Pipeline_MatchesOriginalStylesheets_OnGeneratedInput(int baseMembers, string namingMethod)
    {
        int mb = int.TryParse(Environment.GetEnvironmentVariable("PT_DIFF_MB"), out var m) ? m : 2;
        string dir = Directory.CreateTempSubdirectory("pt-diff-").FullName;

        try
        {
            string input = Path.Combine(dir, "reflection.org");
            LargeReflectionGenerator.Write(input, mb * 1024L * 1024L, baseMembers);

            string[] args = ["project=Big", "IncludeAllMembersTopic=true", "derivedTypesLimit=0", "namingMethod=" + namingMethod,
                "projectName=Big", "maxProjectNameLength=8"];

            // The original chain (grouping is out of scope, so ungrouped = nofilenames, as in the pipeline)
            string x = Directory.CreateDirectory(Path.Combine(dir, "xslt")).FullName;
            XsltOracle.Program.Transform("ApplyVSDocModel", input, Path.Combine(x, "reflection.ungrouped"), args, TextWriter.Null);
            File.Copy(Path.Combine(x, "reflection.ungrouped"), Path.Combine(x, "reflection.nofilenames"));
            XsltOracle.Program.Transform("AddFilenames", Path.Combine(x, "reflection.nofilenames"), Path.Combine(x, "reflection.xml"), args, TextWriter.Null);
            XsltOracle.Program.Transform("ReflectionToManifest", Path.Combine(x, "reflection.xml"), Path.Combine(x, "manifest.xml"), args, TextWriter.Null);
            XsltOracle.Program.Transform("CreateVSToc", Path.Combine(x, "reflection.xml"), Path.Combine(x, "toc.xml"), args, TextWriter.Null);

            string p = Path.Combine(dir, "port");
            var stderr = new StringWriter();
            int exit = ProductionTransform.Program.Run(["pipeline", input, "--out", p, .. args.SelectMany(a => new[] { "--arg", a })],
                TextWriter.Null, stderr);
            Assert.True(exit == 0, stderr.ToString());

            foreach(var file in new[] { "reflection.ungrouped", "reflection.nofilenames", "reflection.xml", "manifest.xml", "toc.xml" })
                XmlEquivalence.AssertEquivalentFiles(Path.Combine(x, file), Path.Combine(p, file));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
