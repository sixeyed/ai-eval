import subprocess, sys, pathlib
D = pathlib.Path("src/Sandcastle.ProductionTransforms")
M = [
 ("OT-5 extension check", "ApplyVSDocModel/MemberLists.cs", '|| (!eii && member.HasSubsubgroup("extension"))', ''),
 ("TT-13 list order", "ApplyVSDocModel/ApplyVSDocModelTransform.cs", 'AddMemberlistApi(type, record, "property", "", "Properties");\n        AddMemberlistApi(type, record, "event", "", "Events");', 'AddMemberlistApi(type, record, "event", "", "Events");\n        AddMemberlistApi(type, record, "property", "", "Properties");'),
 ("GSS-3 sort by name", "ApplyVSDocModel/SignatureSets.cs", '.ThenBy(FirstParameterTypeName, XsltSort.Text)', ''),
 ("GSS-7 keep inline", "ApplyVSDocModel/SignatureSets.cs", 'result.AddRange(sameSignatureSetAllVersions.Where(n => elementId != null && n.Id == elementId));', 'result.AddRange(sameSignatureSetAllVersions.Where(n => elementId != null && (n.Id == elementId || n.Api == elementId)));'),
 ("GSS-13 ordinal compare", "ApplyVSDocModel/SignatureSets.cs", 'XPath.StringCompare(other.Version!, version!) == 1', 'string.CompareOrdinal(other.Version!, version!) > 0'),
 ("GSS-12 third group", "ApplyVSDocModel/SignatureSets.cs", 'if(context.VersionGroupCount > 2)', 'if(context.VersionGroupCount > 99)'),
 ("GSS-15 translate", "ApplyVSDocModel/SignatureSets.cs", 'XPath.Translate(name, ".", "#")', 'name'),
 ("MLE-4 any eii", "ApplyVSDocModel/MemberLists.cs", 'OverloadSet(memberSet, member, firstEiiOnly: true)', 'OverloadSet(memberSet, member, firstEiiOnly: false)'),
 ("MLE-1 dedupe", "ApplyVSDocModel/MemberLists.cs", 'foreach(var member in members.Where(m => !(m is ElementEntry { RepeatsPrecedingSibling: true })))\n        {\n            if(member.IsEii)', 'foreach(var member in members)\n        {\n            if(member.IsEii)'),
 ("UAN-2 notopic", "ApplyVSDocModel/ApplyVSDocModelTransform.cs", 't.HasSubgroup("enumeration"))', 't.HasSubgroup("enumeration") && false)'),
 ("ALD-6 noAptca", "ApplyVSDocModel/ApplyVSDocModelTransform.cs", 'if(addNoAptca && !hasAptca)', 'if(addNoAptca)'),
 ("ALD-4 file version", "ApplyVSDocModel/ApplyVSDocModelTransform.cs", 'version + " (" + file + ")"', 'file'),
 ("TT-7 enum family", "ApplyVSDocModel/ApplyVSDocModelTransform.cs", 'case "family" when derivedTypesTopicId.Length != 0:', 'case "family" when derivedTypesTopicId.Length != 0 && !isEnumeration:'),
 ("UAN-9 drop topicdata", "ApplyVSDocModel/ApplyVSDocModelTransform.cs", 'result.Add(child);   // UAN-9', 'if(child.Name != "topicdata") result.Add(child);'),
 ("GSS-5 endswith", "ApplyVSDocModel/SignatureSets.cs", 'XPath.Contains(n.IdOrApi, signature) && XPath.SubstringAfter(n.IdOrApi, signature).Length == 0', 'n.IdOrApi.EndsWith(signature, StringComparison.Ordinal)'),
 ("GSS-18 trailing paren", "ApplyVSDocModel/MemberLists.cs", 'return XPath.SubstringAfter(memberId, "(").Length != 0 ? XPath.SubstringBefore(memberId, "(") : memberId;', 'return memberId.Contains(\'(\') ? XPath.SubstringBefore(memberId, "(") : memberId;'),
 ("AVD-4 dual", "ApplyVSDocModel/ApplyVSDocModelTransform.cs", 'if(record.Apidata.Any(a => a.Group == "type"))', 'if(record.Apidata.FirstOrDefault().Group == "type")'),
 ("UAN-4 container order", "ApplyVSDocModel/ApplyVSDocModelTransform.cs", 'child.Elements("library").Select(l => AddLibraryAssemblyData(l, addNoAptca: true)),\n                        child.Elements("namespace"),', 'child.Elements("namespace"),\n                        child.Elements("library").Select(l => AddLibraryAssemblyData(l, addNoAptca: true)),'),
 ("TOC-20 order", "CreateVSToc/CreateVSTocTransform.cs", '["Properties", "Methods",', '["Methods", "Properties",'),
 ("TOC-25 conflict", "CreateVSToc/CreateVSTocTransform.cs", 'if(api.HasApiGroup("type") && api.HasTopicGroup("api"))\n            return TocTemplate.Type;\n\n        if(api.HasApiGroup("namespace"))\n            return TocTemplate.Namespace;', 'if(api.HasApiGroup("namespace"))\n            return TocTemplate.Namespace;\n\n        if(api.HasApiGroup("type") && api.HasTopicGroup("api"))\n            return TocTemplate.Type;'),
 ("TOC-22 doc order", "CreateVSToc/CreateVSTocTransform.cs", 'foreach(var api in DeclaredApis(member, declaredPrefix))\n            foreach(var child in index.Key(api))', 'foreach(var child in index.Key(DeclaredApis(member, declaredPrefix)))\n            {}\n        foreach(var api in DeclaredApis(member, declaredPrefix).Reverse())\n            foreach(var child in index.Key(api))'),
 ("AF-9 suffix on hash", "AddFilenames/FileNameGenerator.cs", 'newName = String.Format(CultureInfo.InvariantCulture, "{0}_{1}", memberName, idx);', 'newName = String.Format(CultureInfo.InvariantCulture, "{0}_{1}", newName, idx);'),
]
results = []
for name, f, old, new in M:
    p = D / f; s = p.read_text()
    if s.count(old) != 1:
        results.append((name, "SKIP (pattern count %d)" % s.count(old))); continue
    p.write_text(s.replace(old, new))
    try:
        r = subprocess.run(["dotnet", "test", "--filter", "FullyQualifiedName~MatchesFixture"], capture_output=True, text=True)
        out = r.stdout
        line = [l for l in out.splitlines() if "Passed!" in l or "Failed!" in l or " error " in l]
        results.append((name, "KILLED" if r.returncode != 0 else "SURVIVED", (line[0].strip()[:90] if line else "")))
    finally:
        p.write_text(s)
for r in results: print(*r, sep=" | ")
