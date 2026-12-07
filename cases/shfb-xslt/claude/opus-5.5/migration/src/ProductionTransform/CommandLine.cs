namespace ProductionTransform;

/// <summary>
/// <c>ProductionTransform &lt;transform&gt; &lt;input.xml&gt; --out &lt;output&gt; [--arg name=value ...]</c>
/// </summary>
internal sealed record CommandLine(string Transform, string Input, string? Output, IReadOnlyDictionary<string, string> Arguments)
{
    public static readonly string[] Transforms = ["ApplyVSDocModel", "AddFilenames", "ReflectionToManifest", "CreateVSToc", "pipeline"];

    public const string Usage = """
        Usage: ProductionTransform <transform> <input.xml> --out <output> [--arg name=value ...]

          <transform>  ApplyVSDocModel | AddFilenames | ReflectionToManifest | CreateVSToc | pipeline
          --out        The output file. For 'pipeline' this is a folder that receives reflection.ungrouped,
                       reflection.nofilenames, reflection.xml, manifest.xml and toc.xml. If it's omitted for
                       a single transform, the output goes to the console.
          --arg        A stylesheet parameter. Unknown names are ignored, as XSLT ignores them.
                         ApplyVSDocModel: project, IncludeAllMembersTopic, derivedTypesLimit
                         AddFilenames:    namingMethod (Guid | MemberName | HashedMemberName)
                         CreateVSToc:     projectName, maxProjectNameLength
        """;

    /// <summary>Parses the arguments, or returns an error message.</summary>
    public static (CommandLine? CommandLine, string? Error) Parse(IReadOnlyList<string> args)
    {
        var positional = new List<string>();
        var arguments = new Dictionary<string, string>(StringComparer.Ordinal);
        string? output = null;

        for(int i = 0; i < args.Count; i++)
        {
            string a = args[i];

            if(a is "--out" or "-o")
            {
                if(++i >= args.Count)
                    return (null, "--out needs a value.");

                output = args[i];
            }
            else if(a.StartsWith("--out=", StringComparison.Ordinal))
                output = a["--out=".Length..];
            else if(a == "--arg")
            {
                if(++i >= args.Count)
                    return (null, "--arg needs a name=value pair.");

                if(AddArgument(arguments, args[i]) is { } error)
                    return (null, error);
            }
            else if(a.StartsWith("--arg=", StringComparison.Ordinal))
            {
                if(AddArgument(arguments, a["--arg=".Length..]) is { } error)
                    return (null, error);
            }
            else if(a.StartsWith("--", StringComparison.Ordinal) && a.Length > 2)
                return (null, $"Unknown option '{a}'.");
            else
                positional.Add(a);
        }

        if(positional.Count != 2)
            return (null, "Specify a transform and one input XML file.");

        string? transform = Transforms.FirstOrDefault(t => t.Equals(positional[0], StringComparison.OrdinalIgnoreCase));

        if(transform == null)
            return (null, $"Unknown transform '{positional[0]}'. Use one of: {String.Join(", ", Transforms)}.");

        if(transform == "pipeline" && output == null)
            return (null, "The pipeline needs --out <folder>.");

        return (new CommandLine(transform, positional[1], output, arguments), null);
    }

    /// <summary>
    /// The same rules as XslTransform's <c>/arg:</c> handling (ENG-3): split on '=' and ignore anything that
    /// isn't exactly a name and a value, so a value containing '=' is dropped. A repeated name made
    /// XsltArgumentList.AddParam throw, and XslTransform crashed. Here it is reported as an error.
    /// </summary>
    private static string? AddArgument(Dictionary<string, string> arguments, string nameValue)
    {
        string[] pair = nameValue.Split('=');

        if(pair.Length != 2)
            return null;

        if(!arguments.TryAdd(pair[0], pair[1]))
            return $"The argument '{pair[0]}' is specified more than once.";

        return null;
    }
}
