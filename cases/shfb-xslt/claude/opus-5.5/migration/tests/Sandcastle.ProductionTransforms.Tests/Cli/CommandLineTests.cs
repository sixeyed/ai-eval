using ProductionTransform;
using Sandcastle.ProductionTransforms.Tests.Harness;

namespace Sandcastle.ProductionTransforms.Tests.Cli;

public class CommandLineTests
{
    [Fact]
    [Rule("ENG-3")]
    public void Args_SplitOnEquals_IgnoreMalformed()
    {
        var (cl, error) = CommandLine.Parse(["ApplyVSDocModel", "in.xml", "--out", "out.xml",
            "--arg", "project=P", "--arg", "a=b=c", "--arg", "noequals", "--arg=derivedTypesLimit=3", "--arg", "empty="]);

        Assert.Null(error);
        Assert.Equal(new Dictionary<string, string> { ["project"] = "P", ["derivedTypesLimit"] = "3", ["empty"] = "" }, cl!.Arguments);
        Assert.Equal("out.xml", cl.Output);
    }

    [Fact]
    [Rule("ENG-3")]
    public void Args_RepeatedName_IsAnError() =>
        Assert.NotNull(CommandLine.Parse(["CreateVSToc", "in.xml", "--arg", "projectName=A", "--arg", "projectName=B"]).Error);

    [Theory]
    [InlineData("applyvsdocmodel", "ApplyVSDocModel")]
    [InlineData("Pipeline", "pipeline")]
    public void TransformNames_AreCaseInsensitive(string given, string expected) =>
        Assert.Equal(expected, CommandLine.Parse([given, "in.xml", "--out", "x"]).CommandLine!.Transform);

    [Theory]
    [InlineData("Unknown", "in.xml")]
    [InlineData("pipeline", "in.xml")]          // no --out folder
    [InlineData("AddFilenames")]                // no input
    [InlineData("AddFilenames", "a.xml", "b.xml")]
    public void BadCommandLines_Exit1(params string[] args)
    {
        var stderr = new StringWriter();
        Assert.Equal(1, Program.Run(args, TextWriter.Null, stderr));
        Assert.Contains("Usage:", stderr.ToString());
    }

    [Fact]
    public void MissingInput_Exit1()
    {
        var stderr = new StringWriter();
        Assert.Equal(1, Program.Run(["AddFilenames", "does-not-exist.xml", "--out", Path.GetTempFileName()], TextWriter.Null, stderr));
        Assert.Contains("could not be loaded", stderr.ToString());
    }

    [Fact]
    public void MalformedInput_Exit1_AndLeavesNoOutput()
    {
        string dir = Directory.CreateTempSubdirectory().FullName;
        string input = Path.Combine(dir, "bad.xml"), output = Path.Combine(dir, "out.xml");
        File.WriteAllText(input, "<reflection><apis><api id='x'></apis>");

        var stderr = new StringWriter();
        Assert.Equal(1, Program.Run(["ReflectionToManifest", input, "--out", output], TextWriter.Null, stderr));
        Assert.Contains("not well-formed", stderr.ToString());
        Assert.False(File.Exists(output));
    }
}
