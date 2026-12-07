using System.Text;
using System.Xml.Linq;
using Sandcastle.ProductionTransforms.Xslt;

namespace Sandcastle.ProductionTransforms.ApplyVSDocModel;

/// <summary>
/// GetSignatureSet and the named templates it calls (GSS-1 to GSS-15). Result tree fragments become lists:
/// <c>List&lt;XElement&gt;</c> where the fragment holds copied <c>element</c> nodes, and <c>List&lt;Node&gt;</c>
/// where it holds copied <c>api</c> nodes that are only inspected and never written to the output.
/// </summary>
internal sealed partial class ApplyVSDocModelTransform
{
    /// <summary>
    /// GetSignatureSet. <paramref name="current"/> is the caller's context node: <c>$apidataName</c> defaults
    /// to its <c>apidata/@name</c>, and every caller passes that same value. <paramref name="overloadSet"/>
    /// is in document order.
    /// </summary>
    private List<XElement> GetSignatureSet(Node current, IReadOnlyList<Node> overloadSet, IReadOnlyList<string> typeId)
    {
        // GSS-1
        if(overloadSet.Count == 1)
            return WriteElementNode(overloadSet[0], typeId);

        var result = new List<XElement>();

        // GSS-2: an empty set iterates nothing. GSS-3: sort by parameter count, then by the first parameter type's name
        var sorted = overloadSet.OrderBy(n => (double)n.ParameterCount, XsltSort.Number)
            .ThenBy(FirstParameterTypeName, XsltSort.Text);

        var apidataNames = current.Names.ToArray();

        foreach(var member in sorted)
        {
            // GSS-5: id contains the signature, with nothing after its first occurrence
            string signature = GetSignature(member, apidataNames);
            var sameParamSignatureSet = overloadSet.Where(n =>
                XPath.Contains(n.IdOrApi, signature) && XPath.SubstringAfter(n.IdOrApi, signature).Length == 0);

            // GSS-6: same first return type, or both have none
            string returnsType = member.ReturnTypes.FirstOrDefault() ?? String.Empty;
            var sameSignatureSetAllVersions = sameParamSignatureSet.Where(n =>
                n.ReturnTypes.Contains(returnsType) || (returnsType.Length == 0 && !n.HasReturnType)).ToList();

            var sameSignatureSet = RemoveElementsOfSameVersion(sameSignatureSetAllVersions, typeId);

            if(sameSignatureSet.Count > 1)
            {
                // GSS-8: only the first survivor writes the set
                if(sameSignatureSet[0].IdOrApiEquals(member))
                    result.AddRange(WriteSignatureSetElements(member, sameSignatureSet, typeId));
            }
            else
                result.AddRange(WriteElementNode(member, typeId));   // GSS-9
        }

        return result;
    }

    /// <summary>GSS-4: <c>key('index', parameters/parameter[1]//type[1]/@api)/apidata/@name</c></summary>
    private string FirstParameterTypeName(Node n) =>
        index.Key(n.FirstParameterTypes).Select(r => r.Names.FirstOrDefault()).FirstOrDefault(name => name != null) ?? String.Empty;

    /// <summary>GSS-10 to GSS-12: the <c>&lt;element&gt;</c> for a set of same-signature members across versions.
    /// Usually one element. Duplicate api ids among the survivors give one each.</summary>
    private List<XElement> WriteSignatureSetElements(Node member, List<Node> sameSignatureSet, IReadOnlyList<string> typeId)
    {
        // $sameSignatureSet holds api nodes; the version checks use the matching element nodes
        var elementSet = sameSignatureSet.SelectMany(n => WriteElementNode(n, typeId)).ToList();

        // GSS-10: the primary element is the latest version in the first version group
        var primaryVersionGroup = member.VersionGroupNames(1).ToArray();
        string primaryVersionMemberId = GetSignatureWithLatestVersion(primaryVersionGroup, elementSet);

        // Otherwise $sameSignatureSet/*[1]/@id | @api: a union across the fragment and the source document. In
        // practice the context api has no @api, so this is the first survivor's id (see RULES.md GSS-10).
        string primaryMemberId = XPath.NormalizeSpace(primaryVersionMemberId).Length != 0 ?
            XPath.NormalizeSpace(XPath.SubstringBefore(primaryVersionMemberId, ";")) :
            sameSignatureSet[0].Id ?? member.Api ?? String.Empty;

        var result = new List<XElement>();

        // GSS-11: for-each over the survivors with that id. The context is a copied api node, never an
        // element, so only the 'otherwise' branch can run.
        foreach(var primary in sameSignatureSet.Where(n => n.Id == primaryMemberId || n.Api == primaryMemberId))
        {
            var nonPrimary = NonPrimaryVersionElements(primary, primaryMemberId + ";", elementSet, sameSignatureSet, typeId);

            var element = new XElement("element", new XAttribute("api", primaryMemberId));

            if(nonPrimary.Count > 0)
                element.SetAttributeValue("signatureset", String.Empty);

            foreach(var source in ListedElements(typeId, primaryMemberId))
                foreach(var a in XmlCopy.Attributes(source.Element))
                    element.SetAttributeValue(a.Name, a.Value);

            element.Add(nonPrimary);
            result.Add(element);
        }

        return result;
    }

    /// <summary>removeElementsOfSameVersion (GSS-7)</summary>
    private List<Node> RemoveElementsOfSameVersion(List<Node> sameSignatureSetAllVersions, IReadOnlyList<string> typeId)
    {
        var elementSet = sameSignatureSetAllVersions.SelectMany(n => WriteElementNode(n, typeId)).ToList();

        // $sameSignatureSetAllVersions[1]/@id: an empty node-set when absent, which makes every comparison false
        string? firstElementId = sameSignatureSetAllVersions.Count > 0 ? sameSignatureSetAllVersions[0].Id : null;

        // $elementSet//element[@api=$firstElementId]/@*[2]
        var versionValue = firstElementId == null ? [] : elementSet
            .SelectMany(e => e.DescendantsAndSelf("element"))
            .Where(e => (string?)e.Attribute("api") == firstElementId)
            .Select(e => XmlCopy.Attributes(e).ElementAtOrDefault(1)?.Value)
            .Where(v => v != null).Select(v => v!).ToList();

        var result = new List<Node>();

        foreach(var e in elementSet)
        {
            string? elementId = (string?)e.Attribute("api");
            string? second = XmlCopy.Attributes(e).ElementAtOrDefault(1)?.Value;

            if((elementId != null && elementId == firstElementId) || (second != null && versionValue.Any(v => v != second)))
                result.AddRange(sameSignatureSetAllVersions.Where(n => elementId != null && n.Id == elementId));
        }

        return result;
    }

    /// <summary>nonPrimaryVersionElements (GSS-12): version groups 2 and 3 only.</summary>
    private List<XElement> NonPrimaryVersionElements(Node context, string usedIds, List<XElement> elementSet,
      List<Node> sameSignatureSet, IReadOnlyList<string> typeId)
    {
        var result = new List<XElement>();

        if(context.VersionGroupCount <= 1)
            return result;

        string versionMemberId2 = XPath.NormalizeSpace(XPath.SubstringBefore(
            GetSignatureWithLatestVersion([.. context.VersionGroupNames(2)], elementSet), ";"));

        if(XPath.NormalizeSpace(versionMemberId2).Length != 0 && !XPath.Contains(usedIds, versionMemberId2 + ";"))
            foreach(var n in sameSignatureSet.Where(n => n.Id == versionMemberId2 || n.Api == versionMemberId2))
                result.AddRange(WriteElementNode(n, typeId));

        if(context.VersionGroupCount > 2)
        {
            string usedIds2 = usedIds + versionMemberId2 + ";";
            string versionMemberId3 = XPath.NormalizeSpace(XPath.SubstringBefore(
                GetSignatureWithLatestVersion([.. context.VersionGroupNames(3)], elementSet), ";"));

            if(XPath.NormalizeSpace(versionMemberId3).Length != 0 && !XPath.Contains(usedIds2, versionMemberId3 + ";"))
                foreach(var n in sameSignatureSet.Where(n => n.Id == versionMemberId3 || n.Api == versionMemberId3))
                    result.AddRange(WriteElementNode(n, typeId));
        }

        return result;
    }

    /// <summary>GetSignatureWithLatestVersion and IsLatestVersion (GSS-13): <c>"id;"</c> for every element
    /// whose version in the group isn't exceeded by any other (<c>ms:string-compare</c>).</summary>
    private static string GetSignatureWithLatestVersion(string[] versionGroup, List<XElement> signatureSet)
    {
        static string? VersionOf(XElement e, string[] group) =>
            XmlCopy.Attributes(e).FirstOrDefault(a => group.Contains(a.Name.LocalName))?.Value;

        var withVersion = signatureSet.Select(e => (Element: e, Version: VersionOf(e, versionGroup)))
            .Where(x => x.Version != null).ToList();
        var sb = new StringBuilder();

        foreach(var (element, version) in withVersion)
            if(!withVersion.Any(other => XPath.StringCompare(other.Version!, version!) == 1))
                sb.Append((string?)element.Attribute("api")).Append(';');

        return sb.ToString();
    }

    /// <summary>WriteElementNode (GSS-14): an inline element copies itself. An api copies its entry in the type's
    /// <c>elements</c>.</summary>
    private List<XElement> WriteElementNode(Node node, IReadOnlyList<string> typeId)
    {
        if(node is ElementEntry entry)
            return [entry.Element];

        if(node.Id == null)
            return [];

        return [.. ListedElements(typeId, node.Id).Select(e => e.Element)];
    }

    private string[] listedTypeId = [];
    private Dictionary<string, List<ElementEntry>>? listedByApi;

    /// <summary><c>key('index', $typeId)/elements/element[@api=$api]</c>, in document order. It is a lookup
    /// built once for the most recent containing types: a scan per call is quadratic in the size of a type,
    /// and real types list hundreds of inherited members.</summary>
    private IReadOnlyList<ElementEntry> ListedElements(IReadOnlyList<string> typeId, string api)
    {
        if(listedByApi == null || !listedTypeId.AsSpan().SequenceEqual([.. typeId]))
        {
            listedByApi = new Dictionary<string, List<ElementEntry>>(StringComparer.Ordinal);

            foreach(var e in index.Key(typeId).SelectMany(t => t.Elements))
                if(e.Api != null)
                {
                    if(!listedByApi.TryGetValue(e.Api, out var list))
                        listedByApi[e.Api] = list = [];

                    list.Add(e);
                }

            listedTypeId = [.. typeId];
        }

        return listedByApi.TryGetValue(api, out var found) ? found : [];
    }

    /// <summary>GetSignature (GSS-15)</summary>
    private static string GetSignature(Node member, string[] apidataName)
    {
        string memberId = member.IdOrApi;
        string paramString = XPath.SubstringAfter(memberId, "(");
        string tickString = XPath.SubstringAfter(memberId, "``");
        string name = apidataName.FirstOrDefault() ?? String.Empty;

        string memberName = apidataName.Any(n => n is ".ctor" or ".cctor") ? "ctor" :
            member.IsPrivate && member.IsVirtual ? XPath.Translate(name, ".", "#") : name;

        if(tickString.Length > paramString.Length)
            return "." + memberName + "``" + tickString;

        if(paramString.Length != 0)
            return "." + memberName + "(" + paramString;

        return "." + memberName;
    }
}

/// <summary>Helpers for XPath's view of attributes: namespace declarations aren't on the attribute axis.</summary>
internal static class XmlCopy
{
    public static IEnumerable<XAttribute> Attributes(XElement e) => e.Attributes().Where(a => !a.IsNamespaceDeclaration);
}
