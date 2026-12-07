namespace Sandcastle.ProductionTransforms.Tests.Harness;

/// <summary>
/// Tags a test with the RULES.md rule IDs it verifies. <see cref="RuleCoverageTests"/> fails if any rule in
/// RULES.md has neither a tagged test nor a fixture whose params.json lists it.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class RuleAttribute(params string[] ids) : Attribute
{
    public IReadOnlyList<string> Ids { get; } = ids;
}
