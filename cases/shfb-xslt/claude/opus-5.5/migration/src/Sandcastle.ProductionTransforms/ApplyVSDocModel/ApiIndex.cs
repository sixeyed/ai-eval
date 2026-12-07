using System.Xml.Linq;
using Sandcastle.ProductionTransforms.IO;

namespace Sandcastle.ProductionTransforms.ApplyVSDocModel;

/// <summary>XPath document order for the nodes the stylesheet puts in unions. An <c>&lt;api&gt;</c> is
/// <c>(ordinal, 0)</c>; the k-th entry under its <c>elements</c> is <c>(ordinal, k)</c>, with k from 1.</summary>
internal readonly record struct DocOrder(int Api, int Child) : IComparable<DocOrder>
{
    public int CompareTo(DocOrder other) => Api != other.Api ? Api.CompareTo(other.Api) : Child.CompareTo(other.Child);
}

/// <summary>The attributes of one <c>apidata</c> element. A missing attribute is null, an empty node-set.</summary>
internal readonly record struct Apidata(string? Name, string? Group, string? Subgroup, string? Subsubgroup);

/// <summary>
/// A node that can appear in the stylesheet's overload-set unions: an <c>&lt;api&gt;</c> (<see cref="ApiRecord"/>)
/// or an inline <c>&lt;element&gt;</c> under a type's <c>elements</c> (<see cref="ElementEntry"/>). Each member
/// holds the value of one XPath expression evaluated with this node as the context. Node-set valued
/// expressions are arrays, so comparisons can follow XPath's any-match rule.
/// </summary>
internal abstract class Node
{
    public DocOrder Order { get; init; }

    /// <summary><c>local-name() = 'api'</c></summary>
    public abstract bool IsApi { get; }

    /// <summary><c>@id</c> (null when absent)</summary>
    public string? Id { get; init; }

    /// <summary><c>@api</c> (null when absent)</summary>
    public string? Api { get; init; }

    /// <summary><c>string(@id | @api)</c>: the first of the two in attribute order, or empty.</summary>
    public string IdOrApi { get; init; } = String.Empty;

    public Apidata[] Apidata => Values.Apidata;

    /// <summary>The member-level values. Shared and empty for a plain <c>&lt;element api="..."/&gt;</c>, which keeps
    /// those, the bulk of the index, small.</summary>
    protected MemberValues Values { get; init; } = MemberValues.Empty;

    /// <summary><c>apidata</c> elements, for <c>xsl:copy-of select="apidata"</c>. New copies on each call.</summary>
    public IEnumerable<XElement> ApidataElements => Values.ApidataElements.Select(a => a.Create());

    /// <summary><c>proceduredata/@eii</c></summary>
    public string[] EiiValues => Values.Eii;

    /// <summary><c>implements/member/type/@api</c></summary>
    public string[] ImplementsTypes => Values.Implements;

    /// <summary><c>count(parameters/parameter)</c></summary>
    public int ParameterCount => Values.ParameterCount;

    /// <summary><c>parameters/parameter[1]//type[1]/@api</c></summary>
    public string[] FirstParameterTypes => Values.FirstParameterTypes;

    /// <summary><c>returns//type[1]/@api</c>, in document order</summary>
    public string[] ReturnTypes => Values.ReturnTypes;

    /// <summary><c>boolean(returns//type)</c></summary>
    public bool HasReturnType => Values.HasReturnType;

    /// <summary><c>memberdata[@visibility='private']</c></summary>
    public bool IsPrivate => Values.IsPrivate;

    /// <summary><c>proceduredata[@virtual='true']</c></summary>
    public bool IsVirtual => Values.IsVirtual;

    /// <summary>For each top-level <c>versions</c> element, the <c>@name</c> of each <c>versions</c> child (null when absent).</summary>
    public string?[][] VersionGroups => Values.VersionGroups;

    /// <summary><c>containers/type/@api</c></summary>
    public string[] ContainingTypes => Values.ContainingTypes;

    /// <summary><c>containers</c> elements, for copying the library, namespace and type of a declared member.
    /// Equal elements are shared between nodes, so callers must copy their children and never add them.</summary>
    public XElement[] Containers => Values.Containers;

    /// <summary>The values of <c>@id</c> and <c>@api</c> as a node-set, for <c>@id=$memberId or @api=$memberId</c>.</summary>
    public bool IdOrApiEquals(Node other) =>
        (Id != null && (Id == other.Id || Id == other.Api)) || (Api != null && (Api == other.Id || Api == other.Api));

    /// <summary><c>proceduredata/@eii='true'</c> (any)</summary>
    public bool IsEii => Array.IndexOf(EiiValues, "true") >= 0;

    /// <summary><c>string(proceduredata/@eii)='true'</c> (first only)</summary>
    public bool FirstEiiIsTrue => EiiValues.Length != 0 && EiiValues[0] == "true";

    public bool HasSubgroup(string value) => Apidata.Any(a => a.Subgroup == value);

    public bool HasSubsubgroup(string value) => Apidata.Any(a => a.Subsubgroup == value);

    public IEnumerable<string> Names => Apidata.Where(a => a.Name != null).Select(a => a.Name!);

    public IEnumerable<string> Subgroups => Apidata.Where(a => a.Subgroup != null).Select(a => a.Subgroup!);

    public IEnumerable<string> Subsubgroups => Apidata.Where(a => a.Subsubgroup != null).Select(a => a.Subsubgroup!);

    /// <summary><c>string(apidata/@name)</c></summary>
    public string FirstName => Names.FirstOrDefault() ?? String.Empty;

    /// <summary><c>versions/versions[k]/@name</c> (k from 1), as a node-set</summary>
    public IEnumerable<string> VersionGroupNames(int k) =>
        VersionGroups.Where(g => g.Length >= k && g[k - 1] != null).Select(g => g[k - 1]!);

    /// <summary><c>count(versions/versions)</c></summary>
    public int VersionGroupCount => VersionGroups.Sum(g => g.Length);

    /// <summary>Reads the member-level values from an <c>api</c> or <c>element</c>.</summary>
    protected static MemberValues Read(XElement e, IndexContext ctx)
    {
        var pool = ctx.Strings;
        var apidata = new List<Apidata>();
        var apidataElements = new List<CompactElement>();
        var eii = new List<string>();
        var implements = new List<string>();
        var firstParamTypes = new List<string>();
        var returnTypes = new List<string>();
        var versions = new List<string?[]>();
        var containing = new List<string>();
        var containers = new List<XElement>();
        int parameterCount = 0;
        bool hasReturnType = false, isPrivate = false, isVirtual = false;

        foreach(var child in e.Elements())
        {
            if(child.Name.NamespaceName.Length != 0)
                continue;

            switch(child.Name.LocalName)
            {
                case "apidata":
                    apidata.Add(new Apidata(pool.Get((string?)child.Attribute("name")), pool.Get((string?)child.Attribute("group")),
                        pool.Get((string?)child.Attribute("subgroup")), pool.Get((string?)child.Attribute("subsubgroup"))));
                    apidataElements.Add(CompactElement.From(child, pool));
                    break;

                case "proceduredata":
                    if((string?)child.Attribute("eii") is { } v)
                        eii.Add(pool.Get(v)!);

                    isVirtual |= (string?)child.Attribute("virtual") == "true";
                    break;

                case "memberdata":
                    isPrivate |= (string?)child.Attribute("visibility") == "private";
                    break;

                case "implements":
                    implements.AddRange(child.Elements("member").Elements("type").Attributes("api").Select(a => pool.Get(a.Value)!));
                    break;

                case "parameters":
                    var parameters = child.Elements("parameter").ToList();
                    parameterCount += parameters.Count;

                    if(parameters.Count != 0)
                        firstParamTypes.AddRange(FirstTypeApis(parameters[0]).Select(t => pool.Get(t)!));
                    break;

                case "returns":
                    returnTypes.AddRange(FirstTypeApis(child).Select(t => pool.Get(t)!));
                    hasReturnType |= child.Descendants("type").Any();
                    break;

                case "versions":
                    versions.Add([.. child.Elements("versions").Select(v => pool.Get((string?)v.Attribute("name")))]);
                    break;

                case "containers":
                    containers.Add(ctx.SharedContainers(child));
                    containing.AddRange(child.Elements("type").Attributes("api").Select(a => pool.Get(a.Value)!));
                    break;
            }
        }

        return new MemberValues(ToArray(apidata), ToArray(apidataElements), ToArray(eii), ToArray(implements), parameterCount,
            ToArray(firstParamTypes), ToArray(returnTypes), hasReturnType, isPrivate, isVirtual, ToArray(versions),
            ToArray(containing), ToArray(containers));
    }

    /// <summary><c>context//type[1]/@api</c>: <c>type</c> elements below the context that are the first
    /// <c>type</c> child of their parent, in document order.</summary>
    private static IEnumerable<string> FirstTypeApis(XElement context) =>
        context.Descendants("type").Where(t => t.ElementsBeforeSelf("type").Any() == false)
            .Select(t => (string?)t.Attribute("api")).Where(a => a != null).Select(a => a!);

    /// <summary><c>string(@id | @api)</c>: of the two attributes, whichever comes first.</summary>
    protected static string FirstIdOrApi(XElement e, StringPool pool) =>
        pool.Get(e.Attributes().FirstOrDefault(a => a.Name == "id" || a.Name == "api")?.Value) ?? String.Empty;

    /// <summary>Most lists are empty, so share one empty array rather than allocate one per node.</summary>
    private static T[] ToArray<T>(List<T> list) => list.Count == 0 ? [] : [.. list];

    protected sealed record MemberValues(Apidata[] Apidata, CompactElement[] ApidataElements, string[] Eii,
        string[] Implements, int ParameterCount, string[] FirstParameterTypes, string[] ReturnTypes, bool HasReturnType,
        bool IsPrivate, bool IsVirtual, string?[][] VersionGroups, string[] ContainingTypes, XElement[] Containers)
    {
        public static readonly MemberValues Empty = new([], [], [], [], 0, [], [], false, false, false, [], [], []);
    }
}

/// <summary>One <c>&lt;api&gt;</c>.</summary>
internal sealed class ApiRecord : Node
{
    public override bool IsApi => true;

    /// <summary>The <c>elements</c> children, each with its entries (<c>elements/*</c>).</summary>
    public IReadOnlyList<ElementEntry[]> ElementsNodes { get; private init; } = [];

    /// <summary>All <c>elements/element</c> entries, in document order.</summary>
    public IEnumerable<ElementEntry> Elements => ElementsNodes.SelectMany(n => n).Where(e => e.IsElement);

    public static ApiRecord Create(XElement api, int ordinal, IndexContext ctx)
    {
        var v = Read(api, ctx);
        int child = 0;
        var elementsNodes = new List<ElementEntry[]>();

        foreach(var elements in api.Elements("elements"))
        {
            var entries = new List<ElementEntry>();
            var seenApis = new HashSet<string>(StringComparer.Ordinal);

            foreach(var e in elements.Elements())
            {
                var entry = ElementEntry.Create(e, new DocOrder(ordinal, ++child), seenApis, ctx);
                entries.Add(entry);

                if(entry.IsElement && entry.Api != null)
                    seenApis.Add(entry.Api);
            }

            elementsNodes.Add([.. entries]);
        }

        var record = new ApiRecord
        {
            Order = new DocOrder(ordinal, 0),
            Id = ctx.Strings.Get((string?)api.Attribute("id")),
            Api = ctx.Strings.Get((string?)api.Attribute("api")),
            IdOrApi = FirstIdOrApi(api, ctx.Strings),
            Values = v,
            ElementsNodes = elementsNodes,
        };

        return record;
    }
}

/// <summary>One child of an <c>elements</c> list. Usually an <c>&lt;element api="..."/&gt;</c>.</summary>
internal sealed class ElementEntry : Node
{
    public override bool IsApi => false;

    /// <summary>Null for the common <c>&lt;element api="..."/&gt;</c>, which <see cref="Element"/> rebuilds from <see cref="Node.Api"/>.</summary>
    private CompactElement? snapshot;

    /// <summary>A new copy of the element itself, for <c>xsl:copy-of</c>.</summary>
    public XElement Element => snapshot?.Create() ?? new XElement("element", new XAttribute("api", Api!));

    /// <summary><c>self::element</c></summary>
    public bool IsElement { get; init; }

    /// <summary><c>element[apidata]</c>: an inline element, which takes part in unions as itself.</summary>
    public bool HasApidata { get; init; }

    /// <summary><c>@api = preceding-sibling::element/@api</c> (MLE-1)</summary>
    public bool RepeatsPrecedingSibling { get; init; }

    public static ElementEntry Create(XElement e, DocOrder order, IReadOnlySet<string> precedingApis, IndexContext ctx)
    {
        var api = ctx.Strings.Get((string?)e.Attribute("api"));
        bool plain = e.Name == "element" && e.IsEmpty && api != null && e.Attributes().Count() == 1;
        var v = plain ? MemberValues.Empty : Read(e, ctx);

        var entry = new ElementEntry
        {
            Order = order,
            snapshot = plain ? null : CompactElement.From(e, ctx.Strings),
            IsElement = e.Name == "element",
            HasApidata = e.Elements("apidata").Any(),
            RepeatsPrecedingSibling = api != null && precedingApis.Contains(api),
            Id = ctx.Strings.Get((string?)e.Attribute("id")),
            Api = api,
            IdOrApi = FirstIdOrApi(e, ctx.Strings),
            Values = v,
        };

        return entry;
    }
}

/// <summary>Shared state while the index is built.</summary>
internal sealed class IndexContext
{
    private readonly Dictionary<string, XElement> containers = new(StringComparer.Ordinal);

    public StringPool Strings { get; } = new();

    /// <summary>One shared copy of each distinct <c>containers</c> element. Every member of a type has the same one.</summary>
    public XElement SharedContainers(XElement c)
    {
        string key = c.ToString(SaveOptions.DisableFormatting);

        if(!containers.TryGetValue(key, out var shared))
            containers[key] = shared = new XElement(c);

        return shared;
    }
}

/// <summary>
/// Pass 1 of ApplyVSDocModel. It replaces <c>&lt;xsl:key name="index" match="/reflection/apis/api" use="@id"/&gt;</c>
/// and collects the document-level data the templates read: <c>/reflection/assemblies</c>, and the namespace
/// apis for the project topic.
/// </summary>
internal sealed class ApiIndex : ReflectionWalker
{
    /// <summary>This stage copies source nodes (see <see cref="ReflectionWalker"/>).</summary>
    protected override bool RejectNamespaceDeclarations => true;

    private readonly List<ApiRecord> apis = [];
    private readonly IdLookup<ApiRecord> byId = new();
    private readonly Dictionary<string, List<XElement>> assembliesByName = new(StringComparer.Ordinal);
    private IndexContext? context = new();

    public bool IsReflection { get; private set; }

    public List<XElement> AssembliesElements { get; } = [];

    public IReadOnlyList<ApiRecord> Apis => apis;

    public static ApiIndex Build(ReflectionSource input)
    {
        var index = new ApiIndex();

        using(var reader = input.OpenReader())
            index.IsReflection = index.Walk(reader);

        index.context = null;   // the pools are only needed while building

        return index;
    }

    /// <summary><c>key('index', $ids)</c>: de-duplicated, in document order.</summary>
    public List<ApiRecord> Key(IEnumerable<string> ids)
    {
        var result = new List<ApiRecord>();

        foreach(var id in ids)
            result.AddRange(byId.Get(id));

        // Usually already unique and in document order; only sort when it isn't
        for(int i = 1; i < result.Count; i++)
            if(result[i - 1].Order.CompareTo(result[i].Order) >= 0)
                return [.. result.Distinct().OrderBy(r => r.Order)];

        return result;
    }

    public IReadOnlyList<ApiRecord> Key(string? id) => byId.Get(id);

    /// <summary><c>/*/assemblies/assembly[@name=$assembly]</c></summary>
    public IReadOnlyList<XElement> Assemblies(string? name) =>
        name != null && assembliesByName.TryGetValue(name, out var list) ? list : [];

    protected override void OnAssemblies(XElement assemblies)
    {
        AssembliesElements.Add(assemblies);

        foreach(var assembly in assemblies.Elements("assembly"))
            if((string?)assembly.Attribute("name") is { } name)
            {
                if(!assembliesByName.TryGetValue(name, out var list))
                    assembliesByName[name] = list = [];

                list.Add(assembly);
            }
    }

    protected override void OnApi(XElement api)
    {
        var record = ApiRecord.Create(api, apis.Count, context!);
        apis.Add(record);

        if(record.Id != null)
            byId.Add(record.Id, record);
    }
}
