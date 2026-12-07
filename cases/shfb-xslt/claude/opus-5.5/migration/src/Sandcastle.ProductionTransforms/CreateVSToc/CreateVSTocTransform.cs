using System.Xml;
using Sandcastle.ProductionTransforms.IO;
using Sandcastle.ProductionTransforms.Xslt;

namespace Sandcastle.ProductionTransforms.CreateVSToc;

/// <summary>The template that <c>xsl:apply-templates</c> picks for an api (ENG-4).</summary>
internal enum TocTemplate { BuiltIn, Root, RootGroup, NamespaceGroup, Namespace, Type, Member }

/// <summary>
/// Port of CreateVSToc.xsl. Pass 1 (<see cref="TocIndex"/>) indexes the apis. This class then writes the TOC
/// from the index, with one method per template. Each method's comment names the template it ports.
/// </summary>
internal sealed class CreateVSTocTransform
{
    private static readonly string[] MemberListKinds =
        ["Properties", "Methods", "Events", "Operators", "Fields", "AttachedProperties", "AttachedEvents"];

    private readonly TocIndex index;
    private readonly XmlWriter writer;
    private readonly string projectName, projectPrefix;
    private readonly double maxProjectNameLength, leftLength, rightLength;

    private CreateVSTocTransform(TocIndex index, XmlWriter writer, CreateVSTocOptions options)
    {
        this.index = index;
        this.writer = writer;
        projectName = options.ProjectName;

        // TOC-1: <xsl:if test="boolean($projectName)"><xsl:value-of select="concat($projectName,'_')"/></xsl:if>
        projectPrefix = projectName.Length != 0 ? projectName + "_" : String.Empty;

        // TOC-2: $leftLength = $maxProjectNameLength div 2 - 1, $rightLength = $maxProjectNameLength - $leftLength - 2
        maxProjectNameLength = options.MaxProjectNameLength;
        leftLength = maxProjectNameLength / 2 - 1;
        rightLength = maxProjectNameLength - leftLength - 2;
    }

    public static void Run(ReflectionSource input, Stream output, CreateVSTocOptions options)
    {
        var index = TocIndex.Build(input);

        using var writer = OutputWriter.Create(output);
        new CreateVSTocTransform(index, writer, options).WriteRoot();
    }

    /// <summary>
    /// The template <c>xsl:apply-templates</c> would choose. All of the stylesheet's api patterns have
    /// priority 0.5, and XslCompiledTransform resolves a conflict in favour of the template declared
    /// <b>last</b>, so the checks run in reverse declaration order (TOC-25). An api that matches none of them
    /// gets the built-in template (TOC-24).
    /// </summary>
    internal static TocTemplate MatchTemplate(TocApi api)
    {
        if(api.HasApiGroup("member"))
            return TocTemplate.Member;

        if(api.HasApiGroup("type") && api.HasTopicGroup("api"))
            return TocTemplate.Type;

        if(api.HasApiGroup("namespace"))
            return TocTemplate.Namespace;

        if(api.HasApiGroup("namespaceGroup"))
            return TocTemplate.NamespaceGroup;

        if(api.HasTopicGroup("rootGroup"))
            return TocTemplate.RootGroup;

        if(api.HasApiGroup("root") || api.HasTopicGroup("root"))
            return TocTemplate.Root;

        return TocTemplate.BuiltIn;
    }

    /// <summary><c>&lt;xsl:template match="/"&gt;</c>: picks the TOC's top level (TOC-3 to TOC-8).</summary>
    private void WriteRoot()
    {
        var apis = index.Apis;
        writer.WriteStartElement("topics");

        if(apis.Any(a => a.HasApiGroup("root")))
            ApplyTemplates(apis.Where(a => a.HasApiGroup("root")));
        else if(apis.Any(a => a.HasTopicGroup("root")))
            ApplyTemplates(apis.Where(a => a.HasTopicGroup("root")));
        else if(apis.Any(a => a.HasTopicGroup("rootGroup")))
            ApplyTemplates(apis.Where(a => a.HasTopicGroup("rootGroup")));
        else if(apis.Any(a => a.HasApiGroup("namespace")))
            ApplyTemplates(apis.Where(a => a.HasApiGroup("namespace")).ByText(a => a.Name));
        else if(apis.Any(a => a.HasApiGroup("type")))
            ApplyTemplates(apis.Where(a => a.HasApiGroup("type") && a.HasTopicGroup("api")).ByText(a => a.Id));   // TOC-7
        else
            ApplyTemplates(apis.Where(a => a.HasApiGroup("member")).ByText(a => a.Id));

        writer.WriteEndElement();
    }

    private void ApplyTemplates(IEnumerable<TocApi> apis)
    {
        foreach(var api in apis)
        {
            switch(MatchTemplate(api))
            {
                case TocTemplate.Root:
                    WriteContainer(api, projectName, sortById: false);
                    break;

                case TocTemplate.RootGroup:
                    // TOC-10: no topic of its own
                    ApplyTemplates(ElementApis(api).ByText(a => a.Name));
                    break;

                case TocTemplate.NamespaceGroup:
                    WriteContainer(api, projectName + "_NamespaceGroup", sortById: false);
                    break;

                case TocTemplate.Namespace:
                    WriteContainer(api, projectName + "_Namespaces", sortById: true);
                    break;

                case TocTemplate.Type:
                    WriteType(api);
                    break;

                case TocTemplate.Member:
                    // TOC-23: <topic id project="{$projectName}" file/>
                    WriteTopicStart(api.Id, projectName, api.File);
                    writer.WriteEndElement();
                    break;

                default:
                    // TOC-24: built-in template, the api's descendant text
                    writer.WriteString(api.BuiltInText);
                    break;
            }
        }
    }

    /// <summary>The root (TOC-9), namespaceGroup (TOC-11) and namespace (TOC-12) templates: a topic whose children
    /// are <c>key('index', elements/element/@api)</c>, sorted by <c>apidata/@name</c> or by <c>@id</c>.</summary>
    private void WriteContainer(TocApi api, string project, bool sortById)
    {
        WriteTopicStart(api.Id, project, api.File);
        var children = ElementApis(api);
        ApplyTemplates(sortById ? children.ByText(a => a.Id) : children.ByText(a => a.Name));
        writer.WriteEndElement();
    }

    /// <summary><c>key('index', elements/element/@api)</c>: only <c>element</c> children count here.</summary>
    private IEnumerable<TocApi> ElementApis(TocApi api) =>
        index.Key(api.Elements.Where(e => e.IsElement && e.Api != null).Select(e => e.Api!));

    /// <summary>GetComponentName (TOC-13)</summary>
    private string GetComponentName(string initialName)
    {
        int componentNameLength = initialName.Length;

        if(XPath.GreaterThanOrEqual(componentNameLength, maxProjectNameLength))
        {
            string left = XPath.Substring(initialName, 1, leftLength);
            string right = XPath.Substring(initialName, componentNameLength - rightLength);
            return left + "_" + right;
        }

        return initialName;
    }

    private string ComponentNameOf(TocApi api) => GetComponentName(projectPrefix + api.Assembly);

    /// <summary>The type template <c>api[apidata/@group='type'][topicdata[@group='api']]</c> (TOC-14).</summary>
    private void WriteType(TocApi type)
    {
        WriteTopicStart(type.Id, ComponentNameOf(type), type.File);
        AddMemberListTopics(type);
        writer.WriteEndElement();
    }

    /// <summary>The "declared" filter <c>elements/*[starts-with(substring-after(@api,':'), $declaredPrefix)]</c> (TOC-19).</summary>
    private static IEnumerable<string> DeclaredApis(TocApi api, string declaredPrefix) =>
        api.Elements.Where(e => e.Api != null && XPath.StartsWith(XPath.SubstringAfter(e.Api, ":"), declaredPrefix)).Select(e => e.Api!);

    /// <summary>AddMemberListTopics (TOC-15 to TOC-20)</summary>
    private void AddMemberListTopics(TocApi type)
    {
        string typeId = type.Id;
        string declaredPrefix = XPath.Substring(typeId, 3) + ".";
        string componentName = ComponentNameOf(type);

        if(!type.Subgroups.Any(s => s is "class" or "structure" or "interface"))
            return;

        // TOC-16: the all members topic, if present
        foreach(var allMembers in index.Key(type.AllMembersTopicIds))
        {
            WriteTopicStart(allMembers.Id, componentName, allMembers.File);
            writer.WriteEndElement();
        }

        // TOC-17 / TOC-18: constructors, in document order
        IEnumerable<string> candidates = type.AllMembersTopicIds.Length != 0 ?
            index.Key(type.AllMembersTopicIds).SelectMany(a => DeclaredApis(a, declaredPrefix)) :
            DeclaredApis(type, declaredPrefix);

        foreach(var ctor in index.Key(candidates).Where(a => a.Subgroups.Contains("constructor")))
            AddMember(ctor, declaredPrefix);

        // TOC-20: the member list topics, in this fixed order
        foreach(var kind in MemberListKinds)
            foreach(var list in index.Key(kind + "." + typeId))
                AddMemberListTree(list);
    }

    /// <summary>AddMemberListTree (TOC-21)</summary>
    private void AddMemberListTree(TocApi list)
    {
        string declaredPrefix = XPath.Substring(list.TypeTopicId, 3) + ".";

        WriteTopicStart(list.Id, ComponentNameOf(list), list.File);

        foreach(var member in index.Key(DeclaredApis(list, declaredPrefix)).ByText(a => a.EiiNameOrName))
            AddMember(member, declaredPrefix);

        writer.WriteEndElement();
    }

    /// <summary>AddMember (TOC-22): recurses through declared elements in element order, not document order.</summary>
    private void AddMember(TocApi member, string declaredPrefix)
    {
        WriteTopicStart(member.Id, ComponentNameOf(member), member.File);

        foreach(var api in DeclaredApis(member, declaredPrefix))
            foreach(var child in index.Key(api))
                AddMember(child, declaredPrefix);

        writer.WriteEndElement();
    }

    private void WriteTopicStart(string id, string project, string file)
    {
        writer.WriteStartElement("topic");
        writer.WriteAttributeString("id", id);
        writer.WriteAttributeString("project", project);
        writer.WriteAttributeString("file", file);
    }
}
