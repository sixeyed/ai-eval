using System.Xml.Linq;
using Sandcastle.ProductionTransforms.Xslt;

namespace Sandcastle.ProductionTransforms.ApplyVSDocModel;

/// <summary>memberListElements, AddMemberlistAPI, overloadTopics and the id helpers.</summary>
internal sealed partial class ApplyVSDocModelTransform
{
    /// <summary><c>key('index', element[not(apidata)]/@api)[filter] | element[apidata][filter]</c> over the
    /// given entries, as a union in document order (AML-3).</summary>
    private List<Node> Members(IEnumerable<ElementEntry> entries, Func<Node, bool>? filter = null)
    {
        var list = entries.Where(e => e.IsElement).ToList();
        IEnumerable<Node> keyed = index.Key(list.Where(e => !e.HasApidata && e.Api != null).Select(e => e.Api!));
        IEnumerable<Node> inline = list.Where(e => e.HasApidata);

        if(filter != null)
        {
            keyed = keyed.Where(filter);
            inline = inline.Where(filter);
        }

        return [.. keyed.Concat(inline).OrderBy(n => n.Order)];
    }

    /// <summary>The shared overload-set test on <c>apidata</c>, built once per context node:
    /// <c>apidata[@name=$apidataName and @subgroup=$subgroup and (@subsubgroup=$subsubgroup or (not(@subsubgroup) and normalize-space($subsubgroup)=''))]</c></summary>
    private static Func<Node, bool> SameNameAndGroupAs(Node current)
    {
        var names = current.Names.ToHashSet(StringComparer.Ordinal);
        var subgroups = current.Subgroups.ToHashSet(StringComparer.Ordinal);
        var subsubgroups = current.Subsubgroups.ToHashSet(StringComparer.Ordinal);
        bool noSubsubgroup = XPath.NormalizeSpace(current.Subsubgroups.FirstOrDefault()).Length == 0;

        return candidate => candidate.Apidata.Any(a => a.Name != null && names.Contains(a.Name) && a.Subgroup != null &&
            subgroups.Contains(a.Subgroup) &&
            ((a.Subsubgroup != null && subsubgroups.Contains(a.Subsubgroup)) || (a.Subsubgroup == null && noSubsubgroup)));
    }

    /// <summary>The EII overload set (UAN-7, MLE-2, OT): EII members of the same interface, name and group.</summary>
    private static List<Node> EiiOverloadSet(MemberSet members, Node current)
    {
        var same = SameNameAndGroupAs(current);
        var interfaces = current.ImplementsTypes;
        return [.. members.SameNameCandidates(current).Where(n => n.IsEii && n.ImplementsTypes.Any(t => Array.IndexOf(interfaces, t) >= 0) && same(n))];
    }

    /// <summary>The non-EII overload set. memberListElements tests only the first <c>proceduredata/@eii</c>
    /// (<c>not(string(proceduredata/@eii)='true')</c>, MLE-4). The other templates test any of them.</summary>
    private static List<Node> OverloadSet(MemberSet members, Node current, bool firstEiiOnly)
    {
        var same = SameNameAndGroupAs(current);
        return [.. members.SameNameCandidates(current).Where(n => !(firstEiiOnly ? n.FirstEiiIsTrue : n.IsEii) && same(n))];
    }

    /// <summary>memberListElements (MLE-1 to MLE-8)</summary>
    private XElement MemberListElements(IReadOnlyList<Node> members, string typeId)
    {
        var elements = new XElement("elements");
        string[] typeIds = [typeId];
        var memberSet = new MemberSet(members);

        foreach(var member in members.Where(m => !(m is ElementEntry { RepeatsPrecedingSibling: true })))
        {
            if(member.IsEii)
            {
                var overloadSet = EiiOverloadSet(memberSet, member);

                if(overloadSet.Count == 0 || !overloadSet[0].IdOrApiEquals(member))
                    continue;

                var signatureSet = GetSignatureSet(member, overloadSet, typeIds);

                if(signatureSet.Count == 1)
                    elements.Add(signatureSet);
                else
                    elements.Add(new XElement("element",
                        new XAttribute("api", EiiOverloadId(typeId, RemoveParametersFromId(member), XPath.Substring(First(member.ContainingTypes), 3))),
                        signatureSet));
            }
            else if(member.HasSubgroup("field"))
                elements.Add(WriteElementNode(member, typeIds));
            else
            {
                var overloadSet = OverloadSet(memberSet, member, firstEiiOnly: true);

                if(overloadSet.Count == 0 || !overloadSet[0].IdOrApiEquals(member))
                    continue;   // MLE-8: no apidata/@name means an empty set and nothing is written

                var signatureSet = GetSignatureSet(member, overloadSet, typeIds);

                if(signatureSet.Count == 1)
                    elements.Add(signatureSet);
                else if(member.HasSubsubgroup("extension"))
                {
                    // MLE-6: <element> with the original attributes, then overload="true", then the children
                    foreach(var e in signatureSet)
                    {
                        var copy = new XElement("element", XmlCopy.Attributes(e).Select(a => new XAttribute(a)));
                        copy.SetAttributeValue("overload", "true");
                        copy.Add(e.Elements().Select(c => new XElement(c)));
                        elements.Add(copy);
                    }
                }
                else
                    elements.Add(new XElement("element",
                        new XAttribute("api", OverloadId(typeId, member.FirstName, member.Subgroups, member.Subsubgroups)),
                        signatureSet));
            }
        }

        return elements;
    }

    /// <summary>AddMemberlistAPI (AML-1 to AML-5)</summary>
    private void AddMemberlistApi(XElement type, ApiRecord record, string subgroup, string subsubgroup, string topicSubgroup,
      Func<Node, bool>? membersFilter = null)
    {
        string typeId = (string?)type.Attribute("id") ?? String.Empty;

        // AML-2: ($subgroup='' and @subsubgroup=$subsubgroup) or ($subsubgroup='' and not(@subsubgroup) and @subgroup=$subgroup)
        membersFilter ??= n => n.Apidata.Any(a =>
            (subgroup.Length == 0 && a.Subsubgroup == subsubgroup) ||
            (subsubgroup.Length == 0 && a.Subsubgroup == null && a.Subgroup == subgroup));

        var members = Members(record.ElementsNodes.SelectMany(n => n), membersFilter);

        if(members.Count == 0)
            return;

        var topicdata = new XElement("topicdata", new XAttribute("name", FirstAttribute(type.Elements("apidata"), "name")),
            new XAttribute("group", "list"), new XAttribute("subgroup", topicSubgroup));

        if(subsubgroup.Length != 0)
            topicdata.SetAttributeValue("subsubgroup", topicSubgroup);

        topicdata.SetAttributeValue("typeTopicId", typeId);

        Write(new XElement("api", new XAttribute("id", topicSubgroup + "." + typeId),
            topicdata,
            type.Elements("apidata"), type.Elements("typedata"), type.Elements("templates"),
            MemberListElements(members, typeId),
            new XElement("containers",
                type.Elements("containers").Elements("library").Select(l => AddLibraryAssemblyData(l, false)),
                type.Elements("containers").Elements("namespace"),
                new XElement("type", new XAttribute("api", typeId)))));
    }

    /// <summary>overloadTopics (OT-1 to OT-7)</summary>
    private void OverloadTopics(XElement type, ApiRecord record, string allMembersTopicId)
    {
        string typeId = (string?)type.Attribute("id") ?? String.Empty;
        var members = Members(record.ElementsNodes.SelectMany(n => n));
        string declaredPrefix = XPath.Substring(typeId, 2) + ".";
        string[] typeIds = [typeId];
        var memberSet = new MemberSet(members);

        foreach(var member in members.Where(m => !(m is ElementEntry { RepeatsPrecedingSibling: true })))
        {
            bool eii = member.IsEii;
            var overloadSet = eii ? EiiOverloadSet(memberSet, member) : OverloadSet(memberSet, member, firstEiiOnly: false);

            // OT-4: declared members are those whose @id starts with the type's id
            var declaredMembers = overloadSet.Where(n => n.Id != null && XPath.StartsWith(XPath.Substring(n.Id, 2), declaredPrefix)).ToList();

            // OT-2
            if(overloadSet.Count <= 1 || !overloadSet[0].IdOrApiEquals(member))
                continue;

            var signatureSet = GetSignatureSet(member, overloadSet, typeIds);

            // OT-3, OT-4, OT-5. OT-7: the allInherited and inherited-containers branches can't be reached after these checks.
            if(signatureSet.Count < 2 || declaredMembers.Count == 0 || (!eii && member.HasSubsubgroup("extension")))
                continue;

            string id = eii ?
                EiiOverloadId(typeId, RemoveParametersFromId(member), XPath.Substring(First(member.ContainingTypes), 3)) :
                OverloadId(typeId, member.FirstName, member.Subgroups, member.Subsubgroups);

            var declared = declaredMembers[0];

            Write(new XElement("api", new XAttribute("id", id),
                new XElement("topicdata",
                    new XAttribute("name", member.FirstName),
                    new XAttribute("group", "list"),
                    new XAttribute("subgroup", "overload"),
                    new XAttribute("memberSubgroup", First(member.Subgroups)),
                    new XAttribute("pseudo", "true"),
                    new XAttribute("allMembersTopicId", allMembersTopicId)),
                member.ApidataElements,
                new XElement("elements", signatureSet),
                new XElement("containers",
                    declared.Containers.Elements("library").Select(l => AddLibraryAssemblyData(l, false)),
                    declared.Containers.Elements("namespace"),
                    declared.Containers.Elements("type"))));
        }
    }

    /// <summary>overloadId (GSS-16)</summary>
    private static string OverloadId(string typeId, string name, IEnumerable<string> subgroup, IEnumerable<string> subsubgroup)
    {
        if(subgroup.Contains("constructor"))
            return "Overload:" + XPath.Substring(typeId, 3) + ".#ctor";

        if(subsubgroup.Contains("operator"))
            return "Overload:" + XPath.Substring(typeId, 3) + ".op_" + name;

        return "Overload:" + XPath.Substring(typeId, 3) + "." + name;
    }

    /// <summary>eiiOverloadId (GSS-17)</summary>
    private static string EiiOverloadId(string typeId, string idWithoutParams, string containingTypeName)
    {
        string idWithoutTicks = XPath.Contains(idWithoutParams, "``") ? XPath.SubstringBefore(idWithoutParams, "``") : idWithoutParams;
        return "Overload:" + XPath.Substring(typeId, 3) + XPath.SubstringAfter(idWithoutTicks, containingTypeName);
    }

    /// <summary>RemoveParametersFromId (GSS-18)</summary>
    private static string RemoveParametersFromId(Node node)
    {
        string memberId = node.IdOrApi;
        return XPath.SubstringAfter(memberId, "(").Length != 0 ? XPath.SubstringBefore(memberId, "(") : memberId;
    }

    private static string First(IEnumerable<string> values) => values.FirstOrDefault() ?? String.Empty;

    private static string FirstAttribute(IEnumerable<XElement> elements, string name) =>
        elements.Attributes(name).Select(a => a.Value).FirstOrDefault() ?? String.Empty;
}
