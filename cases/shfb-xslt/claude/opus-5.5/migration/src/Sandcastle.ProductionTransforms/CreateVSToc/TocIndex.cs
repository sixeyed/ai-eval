using System.Xml.Linq;
using Sandcastle.ProductionTransforms.IO;

namespace Sandcastle.ProductionTransforms.CreateVSToc;

/// <summary>An entry in an api's <c>elements</c> list: <c>elements/*</c>, with its local name and <c>@api</c>.</summary>
internal readonly record struct TocElementRef(bool IsElement, string? Api);

/// <summary>
/// What CreateVSToc.xsl reads from one <c>/reflection/apis/api</c>. Each property is named after the XPath
/// it replaces. Where the stylesheet takes the string value of a node-set, the property holds the first
/// value in document order.
/// </summary>
internal sealed class TocApi
{
    public required int Ordinal { get; init; }

    /// <summary><c>@id</c> (empty when it's missing).</summary>
    public required string Id { get; init; }

    public required bool HasId { get; init; }

    /// <summary>All <c>apidata/@group</c> values, for any-match tests such as <c>apidata/@group='type'</c>.</summary>
    public required string[] ApiGroups { get; init; }

    /// <summary>All <c>topicdata/@group</c> values.</summary>
    public required string[] TopicGroups { get; init; }

    /// <summary>All <c>apidata/@subgroup</c> values.</summary>
    public required string[] Subgroups { get; init; }

    /// <summary><c>apidata/@name</c>, the first in document order.</summary>
    public required string Name { get; init; }

    /// <summary><c>topicdata/@eiiName | apidata/@name</c>, the first in document order.</summary>
    public required string EiiNameOrName { get; init; }

    /// <summary><c>file/@name</c></summary>
    public required string File { get; init; }

    /// <summary><c>containers/library/@assembly</c></summary>
    public required string Assembly { get; init; }

    /// <summary><c>topicdata/@typeTopicId</c></summary>
    public required string TypeTopicId { get; init; }

    /// <summary>All <c>topicdata/@allMembersTopicId</c> values.</summary>
    public required string[] AllMembersTopicIds { get; init; }

    /// <summary><c>elements/*</c> in document order.</summary>
    public required TocElementRef[] Elements { get; init; }

    /// <summary>The text that XSLT's built-in template emits when no template matches this api (TOC-24).
    /// Only filled in for such apis.</summary>
    public string? BuiltInText { get; set; }

    public bool HasApiGroup(string g) => Array.IndexOf(ApiGroups, g) >= 0;

    public bool HasTopicGroup(string g) => Array.IndexOf(TopicGroups, g) >= 0;
}

/// <summary>
/// Pass 1 of CreateVSToc: replaces <c>&lt;xsl:key name="index" match="/reflection/apis/api" use="@id"/&gt;</c>.
/// It keeps one compact <see cref="TocApi"/> per api. The XML itself isn't kept.
/// </summary>
internal sealed class TocIndex : ReflectionWalker
{
    private readonly List<TocApi> apis = [];
    private readonly Dictionary<string, List<TocApi>> byId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> strings = new(StringComparer.Ordinal);

    public IReadOnlyList<TocApi> Apis => apis;

    public static TocIndex Build(ReflectionSource input)
    {
        var index = new TocIndex();

        using(var reader = input.OpenReader())
            index.Walk(reader);

        return index;
    }

    /// <summary><c>key('index', $ids)</c>: every api whose id is one of the ids, de-duplicated, in document
    /// order (TOC-26).</summary>
    public IEnumerable<TocApi> Key(IEnumerable<string> ids)
    {
        var found = new List<TocApi>();

        foreach(var id in ids.Distinct(StringComparer.Ordinal))
            if(byId.TryGetValue(id, out var list))
                found.AddRange(list);

        return found.Distinct().OrderBy(a => a.Ordinal);
    }

    public IEnumerable<TocApi> Key(string id) => byId.TryGetValue(id, out var list) ? list : [];

    protected override void OnApi(XElement api)
    {
        string? firstNamedApidata = null, firstEiiOrName = null, file = null, assembly = null, typeTopicId = null;
        var apiGroups = new List<string>();
        var topicGroups = new List<string>();
        var subgroups = new List<string>();
        var allMembers = new List<string>();
        var elements = new List<TocElementRef>();

        foreach(var child in api.Elements())
        {
            switch(child.Name.LocalName)
            {
                case "apidata" when child.Name.NamespaceName.Length == 0:
                    AddIfPresent(apiGroups, child, "group");
                    AddIfPresent(subgroups, child, "subgroup");

                    if((string?)child.Attribute("name") is { } name)
                    {
                        firstNamedApidata ??= name;
                        firstEiiOrName ??= name;
                    }
                    break;

                case "topicdata" when child.Name.NamespaceName.Length == 0:
                    AddIfPresent(topicGroups, child, "group");
                    AddIfPresent(allMembers, child, "allMembersTopicId");
                    typeTopicId ??= (string?)child.Attribute("typeTopicId");
                    firstEiiOrName ??= (string?)child.Attribute("eiiName");
                    break;

                case "file" when child.Name.NamespaceName.Length == 0:
                    file ??= (string?)child.Attribute("name");
                    break;

                case "containers" when child.Name.NamespaceName.Length == 0:
                    assembly ??= child.Elements("library").Select(l => (string?)l.Attribute("assembly")).FirstOrDefault(a => a != null);
                    break;

                case "elements" when child.Name.NamespaceName.Length == 0:
                    foreach(var e in child.Elements())
                        elements.Add(new TocElementRef(e.Name == "element", (string?)e.Attribute("api") is { } a ? Intern(a) : null));
                    break;
            }
        }

        var idAttr = (string?)api.Attribute("id");
        var record = new TocApi
        {
            Ordinal = apis.Count,
            Id = idAttr ?? String.Empty,
            HasId = idAttr != null,
            ApiGroups = [.. apiGroups],
            TopicGroups = [.. topicGroups],
            Subgroups = [.. subgroups],
            Name = firstNamedApidata ?? String.Empty,
            EiiNameOrName = firstEiiOrName ?? String.Empty,
            File = file ?? String.Empty,
            Assembly = Intern(assembly),
            TypeTopicId = typeTopicId ?? String.Empty,
            AllMembersTopicIds = [.. allMembers],
            Elements = [.. elements],
        };

        // Only an api that no template matches needs its text, for the built-in template (TOC-24)
        if(CreateVSTocTransform.MatchTemplate(record) == TocTemplate.BuiltIn)
            record.BuiltInText = String.Concat(api.DescendantNodes().OfType<XText>().Select(t => t.Value));

        apis.Add(record);

        if(record.HasId)
        {
            if(!byId.TryGetValue(record.Id, out var list))
                byId[record.Id] = list = new List<TocApi>(1);

            list.Add(record);
        }
    }

    private void AddIfPresent(List<string> list, XElement e, string attribute)
    {
        if((string?)e.Attribute(attribute) is { } v)
            list.Add(Intern(v));
    }

    private string Intern(string? s)
    {
        if(s == null)
            return String.Empty;

        if(!strings.TryGetValue(s, out var interned))
            strings[s] = interned = s;

        return interned;
    }
}
