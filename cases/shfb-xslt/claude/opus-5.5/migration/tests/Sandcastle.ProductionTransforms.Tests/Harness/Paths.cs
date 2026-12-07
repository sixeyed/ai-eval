namespace Sandcastle.ProductionTransforms.Tests.Harness;

/// <summary>Locates the working root (the folder holding RULES.md, fixtures/ and migration/).</summary>
public static class Paths
{
    public static string Root { get; } = FindRoot();

    public static string RulesFile => Path.Combine(Root, "RULES.md");

    public static string Fixtures => Path.Combine(Root, "fixtures");

    private static string FindRoot()
    {
        for(var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if(File.Exists(Path.Combine(dir.FullName, "RULES.md")) && Directory.Exists(Path.Combine(dir.FullName, "migration")))
                return dir.FullName;

        throw new InvalidOperationException("Could not find the folder containing RULES.md above " + AppContext.BaseDirectory);
    }
}
