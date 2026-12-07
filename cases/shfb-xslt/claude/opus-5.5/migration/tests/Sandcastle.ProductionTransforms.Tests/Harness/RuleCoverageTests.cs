using System.Reflection;
using System.Text.RegularExpressions;

namespace Sandcastle.ProductionTransforms.Tests.Harness;

/// <summary>
/// Makes "every branch is covered" a mechanical check: every rule ID in RULES.md must be claimed by a test
/// tagged <see cref="RuleAttribute"/> or by a fixture's params.json (fixture tests compare the port's whole
/// output against the original stylesheet's output, so a fixture built to hit a rule verifies it).
/// </summary>
public partial class RuleCoverageTests
{
    public static IReadOnlySet<string> RuleIds() =>
        File.ReadLines(Paths.RulesFile).Select(l => RuleRow().Match(l)).Where(m => m.Success)
            .Select(m => m.Groups[1].Value).ToHashSet();

    [Fact]
    public void RulesFile_HasRules() => Assert.True(RuleIds().Count > 100, "Expected the full branch catalogue");

    [Fact]
    public void EveryRuleInRulesMdHasATest()
    {
        var tagged = typeof(RuleCoverageTests).Assembly.GetTypes().SelectMany(t => t.GetMethods())
            .SelectMany(m => m.GetCustomAttributes<RuleAttribute>()).SelectMany(a => a.Ids);

        var claimed = tagged.Concat(FixtureCatalog.RulesClaimedByFixtures()).ToHashSet();
        var missing = RuleIds().Where(id => !claimed.Contains(id)).Order(StringComparer.Ordinal).ToList();

        Assert.True(missing.Count == 0, "Rules with no test or fixture: " + string.Join(", ", missing));
    }

    [Fact]
    public void NoTestClaimsAnUnknownRule()
    {
        var known = RuleIds();
        var tagged = typeof(RuleCoverageTests).Assembly.GetTypes().SelectMany(t => t.GetMethods())
            .SelectMany(m => m.GetCustomAttributes<RuleAttribute>()).SelectMany(a => a.Ids);
        var unknown = tagged.Concat(FixtureCatalog.RulesClaimedByFixtures()).Where(id => !known.Contains(id)).Distinct().ToList();

        Assert.True(unknown.Count == 0, "Unknown rule ids: " + string.Join(", ", unknown));
    }

    [GeneratedRegex(@"^\|\s*([A-Z]+-\d+)\s*\|")]
    private static partial Regex RuleRow();
}
