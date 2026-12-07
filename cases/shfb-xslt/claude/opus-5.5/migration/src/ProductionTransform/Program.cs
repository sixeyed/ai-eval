using System.Security.Cryptography;
using System.Xml;
using Sandcastle.ProductionTransforms;

namespace ProductionTransform;

/// <summary>
/// A drop-in replacement for SHFB's XslTransform.exe when it runs the four ProductionTransforms stylesheets.
/// It uses compiled C# transforms instead of XSLT. Exit code 0 means success; 1 means failure.
/// </summary>
public static class Program
{
    public static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    /// <summary>The entry point, with injectable writers for tests.</summary>
    public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
    {
        var (commandLine, error) = CommandLine.Parse(args);

        if(commandLine == null)
        {
            stderr.WriteLine(error);
            stderr.WriteLine();
            stderr.WriteLine(CommandLine.Usage);
            return 1;
        }

        // xsl:sort and ms:string-compare use the current culture. In globalization-invariant mode they compare
        // ordinally ('B' before 'a'), so the order can differ from .NET Framework on Windows.
        if(String.Compare("a", "B", StringComparison.CurrentCulture) > 0)
            stderr.WriteLine("Warning: culture data isn't available (globalization-invariant mode), so names are sorted " +
                "by ordinal comparison. The order of some list and overload topics can differ from SHFB on .NET Framework.");

        try
        {
            if(!File.Exists(commandLine.Input))
            {
                stderr.WriteLine($"The input file '{commandLine.Input}' could not be loaded. The file does not exist.");
                return 1;
            }

            if(commandLine.Transform == "pipeline")
                RunPipeline(commandLine, stdout);
            else
                RunSingle(commandLine.Transform, commandLine.Input, commandLine.Output, commandLine.Arguments, stdout);

            return 0;
        }
        catch(XmlException ex)
        {
            stderr.WriteLine($"The input file '{commandLine.Input}' is not well-formed. The error is: {ex.Message}");
        }
        catch(CryptographicException ex)
        {
            // XslTransform printed this advice when the FIPS policy blocked MD5 for GUID file names
            stderr.WriteLine("The MD5 hashing algorithm could not be used to generate GUID topic filenames " +
                $"({ex.Message}). If the FIPS validated cryptographic algorithms policy is enabled, change the " +
                "project's Naming Method to Member Name or Hashed Member Name, which don't rely on MD5.");
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            stderr.WriteLine($"An error occurred during the transformation. The error message is: {ex.Message}");
        }

        return 1;
    }

    private static void RunSingle(string transform, string input, string? output, IReadOnlyDictionary<string, string> args,
      TextWriter stdout)
    {
        var source = ReflectionSource.FromFile(input);

        // Write to a temporary file and move it into place, so a failed run doesn't leave a partial output
        string? temp = output == null ? null : output + ".tmp";
        using(var stream = temp == null ? Console.OpenStandardOutput() : File.Create(temp))
        {
            switch(transform)
            {
                case "ApplyVSDocModel":
                    Transforms.ApplyVSDocModel(source, stream, ApplyVSDocModelOptions.FromXsltArguments(args));
                    break;

                case "AddFilenames":
                    var options = AddFilenamesOptions.FromXsltArguments(args);
                    Transforms.AddFilenames(source, stream, new AddFilenamesOptions { NamingMethod = options.NamingMethod, Log = stdout });
                    break;

                case "ReflectionToManifest":
                    Transforms.ReflectionToManifest(source, stream);
                    break;

                case "CreateVSToc":
                    Transforms.CreateVSToc(source, stream, CreateVSTocOptions.FromXsltArguments(args));
                    break;
            }
        }

        if(temp != null)
            File.Move(temp, output!, overwrite: true);
    }

    /// <summary>
    /// reflection.org → ApplyVSDocModel → reflection.ungrouped (= reflection.nofilenames, because namespace
    /// grouping is out of scope) → AddFilenames → reflection.xml → ReflectionToManifest → manifest.xml, and
    /// CreateVSToc → toc.xml. Each stage receives every --arg and ignores the names it doesn't declare, as
    /// a stylesheet would.
    /// </summary>
    private static void RunPipeline(CommandLine commandLine, TextWriter stdout)
    {
        string dir = commandLine.Output!;
        Directory.CreateDirectory(dir);
        var args = commandLine.Arguments;

        string ungrouped = Path.Combine(dir, "reflection.ungrouped"), noFilenames = Path.Combine(dir, "reflection.nofilenames"),
            reflection = Path.Combine(dir, "reflection.xml");

        stdout.WriteLine("Applying the document model: ApplyVSDocModel");
        RunSingle("ApplyVSDocModel", commandLine.Input, ungrouped, args, stdout);
        File.Copy(ungrouped, noFilenames, overwrite: true);

        stdout.WriteLine("Adding file names: AddFilenames");
        RunSingle("AddFilenames", noFilenames, reflection, args, stdout);

        stdout.WriteLine("Creating the manifest: ReflectionToManifest");
        RunSingle("ReflectionToManifest", reflection, Path.Combine(dir, "manifest.xml"), args, stdout);

        stdout.WriteLine("Creating the table of contents: CreateVSToc");
        RunSingle("CreateVSToc", reflection, Path.Combine(dir, "toc.xml"), args, stdout);
    }
}
