using System.Globalization;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Xsl;

namespace XsltOracle;

/// <summary>
/// THROWAWAY ORACLE. It runs the original, unmodified ProductionTransforms stylesheets with
/// XslCompiledTransform to produce the expected outputs for the synthetic fixtures. It mirrors
/// XslTransformCore.MainEntryPoint (reader, writer, argument and settings handling). The only change is
/// replacing AddFilenames.xsl's script block, in memory, with <see cref="DdueExtensions"/>.
///
///   XsltOracle run &lt;Stylesheet&gt; &lt;input&gt; --out &lt;file&gt; [--arg name=value ...]
///   XsltOracle fixture &lt;fixtureDir&gt; [...]
///
/// Gap: this runs on .NET 10, not on the .NET Framework 4.7.2 that SHFB really uses.
/// </summary>
public static class Program
{
    private static readonly string[] Stages = ["ApplyVSDocModel", "AddFilenames", "ReflectionToManifest", "CreateVSToc"];

    public static int Main(string[] args)
    {
        // The port and its tests use the same fixed culture; xsl:sort and ms:string-compare are culture-sensitive
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(
            Environment.GetEnvironmentVariable("ORACLE_CULTURE") ?? "en-US");

        if(args.Length >= 2 && args[0] == "fixture")
        {
            foreach(var dir in args.Skip(1))
                RunFixture(Path.GetFullPath(dir));

            return 0;
        }

        if(args.Length >= 3 && args[0] == "run")
        {
            string? output = null;
            var xargs = new List<string>();

            for(int i = 3; i < args.Length; i++)
                if(args[i] == "--out") output = args[++i];
                else if(args[i] == "--arg") xargs.Add(args[++i]);

            Transform(args[1], args[2], output ?? throw new ArgumentException("--out required"), xargs, Console.Out);
            return 0;
        }

        Console.Error.WriteLine("usage: XsltOracle run <Stylesheet> <input> --out <file> [--arg n=v]... | fixture <dir>...");
        return 1;
    }

    private static string StylesheetDir()
    {
        for(var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "before", "SHFB", "Source", "XslTransform", "ProductionTransforms");

            if(Directory.Exists(candidate))
                return candidate;
        }

        throw new DirectoryNotFoundException("Could not find before/SHFB/Source/XslTransform/ProductionTransforms");
    }

    /// <summary>Runs one stylesheet exactly as XslTransformCore does.</summary>
    public static void Transform(string stylesheet, string input, string output, IEnumerable<string> nameValueArgs, TextWriter log)
    {
        var xslPath = Path.Combine(StylesheetDir(), stylesheet + ".xsl");
        var transform = new XslCompiledTransform();
        var arguments = new XsltArgumentList();

        if(stylesheet == "AddFilenames")
        {
            // Remove the msxsl:script block, which modern .NET can't compile, and supply its functions as an extension object
            var xsl = XDocument.Load(xslPath);
            xsl.Descendants(XName.Get("script", "urn:schemas-microsoft-com:xslt")).Remove();

            using var xslReader = xsl.CreateReader();
            transform.Load(xslReader, new XsltSettings(true, false), new XmlUrlResolver());
            arguments.AddExtensionObject("urn:ddue-extensions", new DdueExtensions(log));
        }
        else
            transform.Load(xslPath, new XsltSettings(true, true), new XmlUrlResolver());

        // Same argument parsing as XslTransformCore: split on '=', skip anything that isn't exactly a pair
        foreach(var nameValueString in nameValueArgs)
        {
            string[] nameValuePair = nameValueString.Split('=');

            if(nameValuePair.Length != 2)
                continue;

            arguments.AddParam(nameValuePair[0], String.Empty, nameValuePair[1]);
        }

        var readerSettings = new XmlReaderSettings { IgnoreWhitespace = true, CloseInput = true };

        using var reader = XmlReader.Create(File.Open(input, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), readerSettings);
        using var outputStream = File.Open(output, FileMode.Create, FileAccess.Write, FileShare.Read);
        using var writer = XmlWriter.Create(outputStream, transform.OutputSettings);

        transform.Transform(reader, arguments, writer);
    }

    private sealed record ParamsFile(string? Start, List<CaseEntry>? Cases);

    private sealed record CaseEntry(string Name, Dictionary<string, Dictionary<string, string>>? Args);

    /// <summary>Runs the chain for every case in a fixture's params.json and writes the expected files.</summary>
    private static void RunFixture(string dir)
    {
        var pf = JsonSerializer.Deserialize<ParamsFile>(File.ReadAllText(Path.Combine(dir, "params.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        int start = Array.IndexOf(Stages, pf.Start ?? "ApplyVSDocModel");

        foreach(var c in pf.Cases ?? [new CaseEntry("default", null)])
        {
            var caseDir = c.Name == "default" ? dir : Path.Combine(dir, "cases", c.Name);
            Directory.CreateDirectory(caseDir);

            List<string> ArgsFor(string stage) =>
                c.Args != null && c.Args.TryGetValue(stage, out var a) ? a.Select(kv => kv.Key + "=" + kv.Value).ToList() : [];

            // reflection.org -> reflection.ungrouped (grouping is out of scope, so nofilenames is a copy)
            if(start <= 0)
            {
                Transform("ApplyVSDocModel", Path.Combine(dir, "reflection.org"), Path.Combine(caseDir, "reflection.ungrouped"),
                    ArgsFor("ApplyVSDocModel"), Console.Out);
                File.Copy(Path.Combine(caseDir, "reflection.ungrouped"), Path.Combine(caseDir, "reflection.nofilenames"), true);
            }

            if(start <= 1)
            {
                var input = start == 1 ? Path.Combine(dir, "reflection.nofilenames") : Path.Combine(caseDir, "reflection.nofilenames");
                using var log = new StringWriter();
                Transform("AddFilenames", input, Path.Combine(caseDir, "reflection.xml"), ArgsFor("AddFilenames"), log);
                File.WriteAllText(Path.Combine(caseDir, "addfilenames.log"), log.ToString());
            }

            var xml = start <= 1 ? Path.Combine(caseDir, "reflection.xml") : Path.Combine(dir, "reflection.xml");

            if(start <= 2)
                Transform("ReflectionToManifest", xml, Path.Combine(caseDir, "manifest.xml"), ArgsFor("ReflectionToManifest"), Console.Out);

            Transform("CreateVSToc", xml, Path.Combine(caseDir, "toc.xml"), ArgsFor("CreateVSToc"), Console.Out);

            Console.WriteLine($"{Path.GetFileName(dir)}/{c.Name}: ok");
        }
    }
}
