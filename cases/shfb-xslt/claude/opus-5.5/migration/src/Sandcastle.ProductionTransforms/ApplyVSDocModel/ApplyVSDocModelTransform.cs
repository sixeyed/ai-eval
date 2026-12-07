using System.Xml;
using System.Xml.Linq;
using Sandcastle.ProductionTransforms.IO;
using Sandcastle.ProductionTransforms.Xslt;

namespace Sandcastle.ProductionTransforms.ApplyVSDocModel;

/// <summary>
/// Port of ApplyVSDocModel.xsl.
/// <list type="number">
/// <item>Pass 1 (<see cref="ApiIndex"/>) indexes every api, in place of <c>xsl:key</c>.</item>
/// <item>Pass 2 (this class) streams the input again. For each api it writes what the matching template
/// writes: <see cref="UpdateApiNode"/> for namespaces and members, and <see cref="TypeTemplate"/> for types,
/// which adds the list, derived-types and overload topics after the type.</item>
/// </list>
/// The current api is a materialised <see cref="XElement"/>. Other apis are reached only through the index.
/// </summary>
internal sealed partial class ApplyVSDocModelTransform : ReflectionWalker
{
    /// <summary>This stage copies source nodes (see <see cref="ReflectionWalker"/>).</summary>
    protected override bool RejectNamespaceDeclarations => true;

    private readonly ApiIndex index;
    private readonly ApplyVSDocModelOptions options;
    private readonly XmlWriter writer;
    private int ordinal;

    private ApplyVSDocModelTransform(ApiIndex index, ApplyVSDocModelOptions options, XmlWriter writer)
    {
        this.index = index;
        this.options = options;
        this.writer = writer;
    }

    public static void Run(ReflectionSource input, Stream output, ApplyVSDocModelOptions options)
    {
        var index = ApiIndex.Build(input);

        using var writer = OutputWriter.Create(output);
        var transform = new ApplyVSDocModelTransform(index, options, writer);

        // <xsl:template match="/"><reflection> (AVD-1): root attributes aren't copied. AVD-5: no namespace declarations.
        writer.WriteStartElement("reflection");

        if(index.IsReflection)
        {
            // <xsl:apply-templates select="/reflection/assemblies"/> -> copy-of; all of them come before the apis
            foreach(var assemblies in index.AssembliesElements)
                assemblies.WriteTo(writer);

            using var reader = input.OpenReader();
            transform.Walk(reader);
        }

        writer.WriteEndElement();
    }

    /// <summary><c>&lt;xsl:template match="apis"&gt;</c> (AVD-2)</summary>
    protected override void OnApisStart(int index) => writer.WriteStartElement("apis");

    protected override void OnApisEnd(int apisIndex)
    {
        // AVD-3: the project topic, after this apis element's api nodes
        if(XPath.NormalizeSpace(options.Project).Length != 0)
            Write(new XElement("api", new XAttribute("id", "R:" + options.Project),
                new XElement("topicdata", new XAttribute("group", "root")),
                new XElement("elements", index.Apis.Where(a => a.Apidata.Any(d => d.Group == "namespace"))
                    .Select(a => new XElement("element", new XAttribute("api", a.Id ?? String.Empty))))));

        writer.WriteEndElement();
    }

    protected override void OnApi(XElement api)
    {
        // Pass 2 must read the same document as pass 1 (a file changed in between, or a stream factory that
        // doesn't return the same content, would pair apis with the wrong index records)
        var record = ordinal < index.Apis.Count ? index.Apis[ordinal++] : null;

        if(record == null || record.Id != (string?)api.Attribute("id"))
            throw new InvalidDataException("The input changed between the two passes of ApplyVSDocModel.");

        // AVD-4: api[apidata/@group='type'] is declared after api[apidata/@group='member'] and api, so it wins
        if(record.Apidata.Any(a => a.Group == "type"))
            TypeTemplate(api, record);
        else
            Write(UpdateApiNode(api, record));
    }

    private void Write(XElement e) => e.WriteTo(writer);

    /// <summary>updateApiNode (UAN-1 to UAN-10)</summary>
    private XElement UpdateApiNode(XElement api, ApiRecord current)
    {
        var typeId = current.ContainingTypes;

        // UAN-1
        var result = new XElement("api", XmlCopy.Attributes(api).Select(a => new XAttribute(a)));
        var topicdata = new XElement("topicdata", new XAttribute("group", "api"));

        // UAN-2: enum members are marked notopic
        if(index.Key(typeId).Any(t => t.HasSubgroup("enumeration")))
            topicdata.SetAttributeValue("notopic", String.Empty);

        // UAN-3: eiiName = interface name + '.' + member name
        if(current.IsEii)
            topicdata.SetAttributeValue("eiiName",
                (index.Key(current.ImplementsTypes).SelectMany(r => r.Names).FirstOrDefault() ?? String.Empty) + "." + current.FirstName);

        result.Add(topicdata);

        foreach(var child in api.Elements())
        {
            switch(child.Name.LocalName)
            {
                case "containers":
                    // UAN-4: libraries (with assembly data and noAptca), then namespaces, then types
                    result.Add(Containers([child], addNoAptca: true));
                    break;

                case "memberdata":
                    // UAN-5 to UAN-8
                    var memberdata = new XElement("memberdata", XmlCopy.Attributes(child).Select(a => new XAttribute(a)));

                    if(OverloadAttribute(current) is { } overload)
                        memberdata.SetAttributeValue("overload", overload);

                    memberdata.Add(child.Elements());
                    result.Add(memberdata);
                    break;

                default:
                    result.Add(child);   // UAN-9
                    break;
            }
        }

        return result;
    }

    /// <summary>The <c>overload</c> attribute that updateApiNode adds to <c>memberdata</c>, or null.</summary>
    private string? OverloadAttribute(ApiRecord current)
    {
        var typeId = current.ContainingTypes;

        // UAN-6
        if(current.HasSubgroup("field"))
            return null;

        // UAN-10: no containing type means no siblings, so the set is empty
        var siblingApiInfo = SiblingApiInfo(typeId);

        if(current.IsEii)
        {
            // UAN-7
            var overloadSet = EiiOverloadSet(siblingApiInfo, current);

            if(GetSignatureSet(current, overloadSet, typeId).Count > 1)
                return EiiOverloadId(First(typeId), RemoveParametersFromId(current), XPath.Substring(First(typeId), 3));
        }
        else
        {
            // UAN-8
            var overloadSet = OverloadSet(siblingApiInfo, current, firstEiiOnly: false);

            if(GetSignatureSet(current, overloadSet, typeId).Count > 1)
                return OverloadId(First(typeId), current.FirstName, current.Subgroups, current.Subsubgroups);
        }

        return null;
    }

    private string[]? siblingsTypeId;
    private MemberSet siblings = new([]);

    /// <summary><c>$siblingApiInfo</c>: the members listed by the containing types. The members of a type are
    /// usually next to each other in the file, so the last result is kept and reused.</summary>
    private MemberSet SiblingApiInfo(string[] typeId)
    {
        if(siblingsTypeId == null || !siblingsTypeId.AsSpan().SequenceEqual(typeId))
        {
            siblings = new MemberSet(Members(index.Key(typeId).SelectMany(t => t.ElementsNodes.SelectMany(n => n))));
            siblingsTypeId = typeId;
        }

        return siblings;
    }

    /// <summary>
    /// The <c>&lt;containers&gt;</c> block every topic gets: <c>containers/library</c> through
    /// addLibraryAssemblyData, then <c>containers/namespace</c>, then either <c>containers/type</c> or, for
    /// list topics, a new <c>&lt;type api="{typeApi}"/&gt;</c>. Each step collects across all the sources,
    /// as the XPath does.
    /// </summary>
    private XElement Containers(IReadOnlyCollection<XElement> sources, bool addNoAptca, string? typeApi = null) =>
        new("containers",
            sources.Elements("library").Select(l => AddLibraryAssemblyData(l, addNoAptca)),
            sources.Elements("namespace"),
            typeApi == null ? sources.Elements("type") : new XElement("type", new XAttribute("api", typeApi)));

    private XElement Containers(IEnumerable<XElement> sources, bool addNoAptca, string? typeApi = null) =>
        Containers([.. sources], addNoAptca, typeApi);

    private readonly Dictionary<string, (List<string> Versions, bool HasAptca)> assemblyData = new(StringComparer.Ordinal);

    /// <summary>addLibraryAssemblyData (ALD-1 to ALD-6)</summary>
    private XElement AddLibraryAssemblyData(XElement library, bool addNoAptca)
    {
        const string InformationalVersion = "T:System.Reflection.AssemblyInformationalVersionAttribute",
            FileVersion = "T:System.Reflection.AssemblyFileVersionAttribute",
            Aptca = "T:System.Security.AllowPartiallyTrustedCallersAttribute";

        static IEnumerable<string> AttributeValues(XElement assembly, string type) =>
            assembly.Elements("attributes").Elements("attribute")
                .Where(a => a.Elements("type").Any(t => (string?)t.Attribute("api") == type))
                .Elements("argument").Elements("value").Select(v => v.Value);

        string name = (string?)library.Attribute("assembly") ?? String.Empty;

        // Every api repeats its library, so the per-assembly results are computed once
        if(!assemblyData.TryGetValue(name, out var data))
        {
            var assemblies = index.Assemblies((string?)library.Attribute("assembly"));
            var versions = new List<string>();

            foreach(var assembly in assemblies)
            {
                string version = FirstAttribute(assembly.Elements("assemblydata"), "version");
                string? informational = AttributeValues(assembly, InformationalVersion).Cast<string?>().FirstOrDefault();
                string? file = AttributeValues(assembly, FileVersion).Cast<string?>().FirstOrDefault();

                versions.Add(informational ?? (file != null ? version + " (" + file + ")" : version));
            }

            bool hasAptca = assemblies.Any(a => a.Elements("attributes").Elements("attribute")
                .Any(at => at.Elements("type").Any(t => (string?)t.Attribute("api") == Aptca)));

            assemblyData[name] = data = (versions, hasAptca);
        }

        var result = new XElement("library", XmlCopy.Attributes(library).Select(a => new XAttribute(a)));

        foreach(var version in data.Versions)
            result.Add(new XElement("assemblydata", new XAttribute("version", version)));

        if(addNoAptca && !data.HasAptca)
            result.Add(new XElement("noAptca"));

        return result;
    }

    /// <summary>The type template <c>api[apidata/@group='type']</c> (TT-1 to TT-13)</summary>
    private void TypeTemplate(XElement type, ApiRecord record)
    {
        string typeId = (string?)type.Attribute("id") ?? String.Empty;
        bool isEnumeration = record.HasSubgroup("enumeration");

        // TT-1
        string allMembersTopicId = options.IncludeAllMembersTopic && type.Elements("elements").Elements().Any() &&
            record.Apidata.Any(a => a.Subgroup != "enumeration") ? "AllMembers." + typeId : String.Empty;

        // TT-2
        string derivedTypesTopicId = options.DerivedTypesLimit is int limit &&
            type.Elements("family").Elements("descendents").Elements().Count() > limit ? "DerivedTypes." + typeId : String.Empty;

        Write(UpdateTypeApiNode(type, record, typeId, derivedTypesTopicId, allMembersTopicId));

        // TT-10
        if(isEnumeration)
            return;

        var apidata = type.Elements("apidata").ToList();
        string name = FirstAttribute(apidata, "name");

        // TT-11
        if(derivedTypesTopicId.Length != 0)
            Write(new XElement("api", new XAttribute("id", "DerivedTypes." + typeId),
                new XElement("topicdata", new XAttribute("name", name), new XAttribute("group", "list"),
                    new XAttribute("subgroup", "DerivedTypeList"), new XAttribute("typeTopicId", typeId),
                    new XAttribute("allMembersTopicId", allMembersTopicId)),
                TypeDescription(type),
                new XElement("elements", type.Elements("family").Elements("descendents").Elements()
                    .Select(d => new XElement("element", new XAttribute("api", (string?)d.Attribute("api") ?? String.Empty)))),
                Containers(type.Elements("containers"), addNoAptca: false)));

        // TT-12
        if(allMembersTopicId.Length != 0)
            Write(new XElement("api", new XAttribute("id", "AllMembers." + typeId),
                new XElement("topicdata", new XAttribute("name", name), new XAttribute("group", "list"),
                    new XAttribute("subgroup", "members"), new XAttribute("typeTopicId", typeId)),
                TypeDescription(type),
                record.ElementsNodes.Where(n => n.Any(e => e.IsElement)).Select(n => MemberListElements(Members(n), typeId)),
                Containers(type.Elements("containers"), addNoAptca: false, typeApi: typeId)));

        // TT-13 / AML-1: the method list includes extension methods but not operators
        AddMemberlistApi(type, record, "method", "", "Methods",
            n => n.Apidata.Any(a => a.Subgroup == "method" && a.Subsubgroup != "operator"));
        AddMemberlistApi(type, record, "", "operator", "Operators");
        AddMemberlistApi(type, record, "property", "", "Properties");
        AddMemberlistApi(type, record, "event", "", "Events");
        AddMemberlistApi(type, record, "field", "", "Fields");
        AddMemberlistApi(type, record, "", "attachedProperty", "AttachedProperties");
        AddMemberlistApi(type, record, "", "attachedEvent", "AttachedEvents");

        OverloadTopics(type, record, allMembersTopicId);
    }

    /// <summary><c>copy-of apidata</c>, <c>typedata</c> and <c>templates</c>: the type description that every
    /// list topic (derived types, all members, member lists) repeats from its type.</summary>
    private static IEnumerable<XElement> TypeDescription(XElement type) =>
        type.Elements("apidata").Concat(type.Elements("typedata")).Concat(type.Elements("templates"));

    /// <summary>UpdateTypeApiNode (TT-3 to TT-9)</summary>
    private XElement UpdateTypeApiNode(XElement type, ApiRecord record, string typeId, string derivedTypesTopicId,
      string allMembersTopicId)
    {
        var result = new XElement("api", XmlCopy.Attributes(type).Select(a => new XAttribute(a)));

        // TT-3
        var topicdata = new XElement("topicdata", new XAttribute("group", "api"));

        if(XPath.NormalizeSpace(allMembersTopicId).Length != 0)
            topicdata.SetAttributeValue("allMembersTopicId", allMembersTopicId);

        result.Add(topicdata);

        bool isEnumeration = record.HasSubgroup("enumeration");
        int elementsIndex = 0;

        foreach(var child in type.Elements())
        {
            switch(child.Name.LocalName)
            {
                // TT-4/5/6 test self::elements, so a namespaced *:elements is copied by 'otherwise'
                case "elements" when child.Name.NamespaceName.Length == 0:
                    var entries = record.ElementsNodes[elementsIndex++];

                    if(isEnumeration)
                        result.Add(child);   // TT-4
                    else if(XPath.NormalizeSpace(allMembersTopicId).Length == 0)
                    {
                        // TT-5. TT-6: dropped when there's an all members topic.
                        if(entries.Any(e => e.IsElement))
                            result.Add(MemberListElements(Members(entries), typeId));
                    }
                    break;

                case "family" when derivedTypesTopicId.Length != 0:
                    // TT-7
                    result.Add(new XElement("family",
                        child.Elements("ancestors"),
                        new XElement("descendents", new XAttribute("derivedTypes", derivedTypesTopicId),
                            new XElement("type", new XAttribute("api", derivedTypesTopicId), new XAttribute("ref", "true")))));
                    break;

                case "containers":
                    // TT-8
                    result.Add(Containers([child], addNoAptca: false));
                    break;

                default:
                    result.Add(child);   // TT-9
                    break;
            }
        }

        return result;
    }
}
