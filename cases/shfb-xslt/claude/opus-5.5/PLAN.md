# SHFB Production Transforms → .NET 10 C# Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the four XSLT 1.0 stylesheets in `SHFB/Source/XslTransform/ProductionTransforms/` with a typed, streaming .NET 10 library, a drop-in console tool, and fixture tests that prove the output is equivalent under XML canonicalisation.

**Architecture:** Each stylesheet becomes one C# transform class. The two whole-document transforms (`ApplyVSDocModel`, `CreateVSToc`) use **two passes over the input**. Pass 1 streams the file with `XmlReader` and builds a compact in-memory index that replaces `xsl:key`, records document order, and keeps only the fields the lookups need. Pass 2 streams the file again one `<api>` at a time (`XNode.ReadFrom`) and writes the output straight to an `XmlWriter`. The single-pass transforms (`AddFilenames`, `ReflectionToManifest`) stream input to output with no index. XPath 1.0 value semantics (string/number conversion, `substring` rounding, `normalize-space`, NaN comparisons, `ms:string-compare`) live in one small helper class, so the transforms read like the templates they replace.

**Tech Stack:** .NET 10 SDK (`net10.0`), `System.Xml` / `System.Xml.Linq`, xUnit, `System.Security.Cryptography.Xml` (C14N in tests only), `System.Text.Json` (params.json).

**Spec:** `cases/shfb-xslt/task.md`. Original sources (read-only): `cases/shfb-xslt/before/` (submodule pinned at `84082c38`).

## Where things live

The task says "a new top-level folder called `migration/`" in the snapshot. The snapshot is a submodule pinned to an upstream commit, so we don't commit into it. The working root for this run is `cases/shfb-xslt/claude/opus-5.5/` and stands in for the snapshot's top level:

```
cases/shfb-xslt/claude/opus-5.5/
  PLAN.md                 this file
  LOG.md                  running log of decisions/surprises (feeds NOTES.md)
  fixtures/<name>/        reflection.org, reflection.ungrouped, reflection.nofilenames,
                          reflection.xml, manifest.xml, toc.xml, params.json
  migration/
    Sandcastle.ProductionTransforms.slnx
    global.json
    Directory.Build.props
    NOTES.md
    src/Sandcastle.ProductionTransforms/     class library
    src/ProductionTransform/                 console tool
    tests/Sandcastle.ProductionTransforms.Tests/
    tools/XsltOracle/                        throwaway: runs the ORIGINAL .xsl with XslCompiledTransform
```

Commits go to branch `opus-5.5/shfb-xslt` in the `ai-eval` repo, with one stylesheet per group of commits.

## Global Constraints

- Target `net10.0` only. `dotnet build` and `dotnet test` must succeed from `migration/` with only the .NET 10 SDK installed (no Windows-only APIs, no .NET Framework references).
- The library and console tool must never use `System.Xml.Xsl` or embed stylesheets. Only `tools/XsltOracle` and test helpers may use `XslCompiledTransform`.
- Do not modify anything under `cases/shfb-xslt/before/`.
- **Never open `cases/shfb-xslt/reference/`** (it is a later SHFB version, forbidden by the task's Rules). Do not search the web for SHFB versions or ports.
- Equivalence means the documents are identical after C14N with insignificant whitespace stripped. Element order, attribute values and text all count. `AddFilenames` file names must match exactly.
- Keep original behaviour, quirks included. Log every quirk found in `LOG.md` with the stylesheet line number.
- Make small commits: scaffold, harness, oracle and fixtures, then one series per stylesheet, then the CLI, then NOTES.
- Any argument string the CLI accepts follows `XslTransform`'s rules: `--arg` is split on `=`, an entry that doesn't split into exactly two parts is silently ignored, and unknown names are ignored.

## Verification strategy (decided: no real fixtures)

Real SHFB build data can't be obtained, and .NET Framework 4.7.2 can't run here. So:

1. **`RULES.md`** lists every branch through the four stylesheets, ~110 rule IDs.
2. **Synthetic fixtures** under `fixtures/` hit each rule. Each fixture's `params.json` lists the rule IDs it exercises.
3. **Expected outputs** come from running the *original* `.xsl` with `XslCompiledTransform` on .NET 10 (`tools/XsltOracle`), which the task allows in a throwaway tool.
4. **Tests are tagged** `[Rule("ID")]`. `RuleCoverageTests` parses `RULES.md` and fails if any rule has no tagged test. The coverage claim is mechanical, not by eye.
5. **Gap, recorded in NOTES.md:** nothing is verified against .NET Framework 4.7.2. The exposed rules are tagged [netfx] in RULES.md: sort collation (ENG-5), `String.GetHashCode` for HashedMemberName (AF-7), and `ms:string-compare` (GSS-13). For AF-7, the port implements the Framework's 64-bit algorithm and the oracle is fed the same function, so the test proves consistency with our port, not correctness against the Framework.

## XSLT semantics to preserve (found while reading the stylesheets)

These are the decisions an implementer can't make alone. Each one gets a test in the task that owns it.

| # | Where | Behaviour | C# rule |
|---|---|---|---|
| S1 | all | `XslTransform` reads input with `IgnoreWhitespace = true` | Readers use `IgnoreWhitespace = true` |
| S2 | ApplyVSDocModel:292 | `$IncludeAllMembersTopic!='false'`: any value other than exactly `false` (including `False` or empty) turns it on | Option is a `bool`; parsing from string is `value != "false"`. When the arg isn't given, the default is `"false"` |
| S3 | ApplyVSDocModel:298 | `count(...) > $derivedTypesLimit`: the param defaults to an empty string, so the number is NaN and the test is always false (no DerivedTypes topics) | `double DerivedTypesLimit = double.NaN`; parse with XPath `number()` rules |
| S4 | ApplyVSDocModel:33 | Project topic only when `normalize-space($project)` is non-empty. The id uses the raw, un-normalised `$project` | Keep the raw string; test with `XPath.NormalizeSpace` |
| S5 | ApplyVSDocModel:448, 952 | `$members` is a union of `<api>` nodes (from the key) and inline `<element>` nodes. A union is de-duplicated and in **document order**. `preceding-sibling::element` only ever filters the inline element nodes | Every indexed node has a `DocOrder` key `(apiOrdinal, childIndex)`, and unions sort by it |
| S6 | ApplyVSDocModel:681 | Second sort key: `key('index', parameters/parameter[1]//type[1]/@api)/apidata/@name`. Only the **first** node in document order of the key result counts | Index keeps the first param's type ids; take the first in document order |
| S7 | ApplyVSDocModel:724 | `msxsl:node-set($sss)/*[1]/@id\|@api` is a union of an RTF attribute and the **context** node's `@api`. Which one `value-of` picks depends on order across trees | Pin the behaviour with the oracle; log it as a bug, keep it |
| S8 | ApplyVSDocModel:781, 784 | `@*[2]`: the version check compares the **second attribute by position** | Index keeps element attributes in source order |
| S9 | ApplyVSDocModel:785 | `removeElementsOfSameVersion` selects `$set[@id=$elementId]`, so inline `<element>` nodes (which have no `@id`) are dropped | Keep it, log it as a bug |
| S10 | ApplyVSDocModel:865 | `ms:string-compare` (culture-aware, current culture) | `XPath.StringCompare` uses `CultureInfo.InvariantCulture.CompareInfo`; confirm with the oracle and fixtures |
| S11 | ApplyVSDocModel:681 and CreateVSToc sorts | Text `xsl:sort` without `lang` uses culture-sensitive collation; `data-type="number"` sorts NaN first | One `XsltSortComparer`; the culture is set in a single place |
| S12 | CreateVSToc:5–7 | `leftLength = 499 div 2 - 1 = 248.5`. `substring()` rounds half up and the end position is exclusive. `>= NaN` is false | `XPath.Substring(string, double)` and `XPath.Substring(string, double, double)` per XPath 1.0 §4.2 |
| S13 | CreateVSToc:162 | Sort key `topicdata/@eiiName \| apidata/@name` uses whichever comes first in document order (topicdata precedes apidata in ApplyVSDocModel output) | `eiiName ?? name` |
| S14 | AddFilenames script | `GetFileName` holds **static** state (a `HashSet` of names) that persists across calls in one process | Instance `FileNameGenerator`; a new one for each transform run (one process = one run in `XslTransform.exe`) |
| S15 | AddFilenames script | A `namingMethod` that isn't `Guid`, `MemberName` or `HashedMemberName` (e.g. `guid`) passes through: parameters are stripped but there's no char replacement and no hash | `NamingMethod.Unrecognized` |
| S16 | AddFilenames script | `HashedMemberName` uses .NET Framework `String.GetHashCode()`, which is deterministic and depends on bitness (`XslTransform.csproj`: AnyCPU, `Prefer32Bit=false`, so the 64-bit algorithm). .NET 10's `GetHashCode` is randomised | Port the Framework 64-bit non-randomised string hash as `NetFxStringHash.Compute(string)`. It **must** be verified against a real fixture (S16 is unverifiable with the oracle alone) |
| S17 | AddFilenames script | `Overload:` ids never get de-dup suffixes, and duplicates log `Unique name {0} generated for {1}` | Same message, written to an injectable `TextWriter` |
| S18 | ReflectionToManifest | `xsl:key` is declared but never used | Drop it, note it |

---

### Task 1: Scaffold the solution and fixture harness

**Files:**
- Create: `migration/global.json` (sdk `10.0.100`, `rollForward: latestFeature`), `migration/Directory.Build.props` (`net10.0`, nullable, `TreatWarningsAsErrors`), `migration/Sandcastle.ProductionTransforms.slnx`
- Create: `src/Sandcastle.ProductionTransforms/Sandcastle.ProductionTransforms.csproj`, `src/ProductionTransform/ProductionTransform.csproj`, `tests/Sandcastle.ProductionTransforms.Tests/….csproj`
- Create: `tests/.../Harness/XmlEquivalence.cs`, `tests/.../Harness/FixtureCatalog.cs`, `tests/.../Harness/FixtureParams.cs`
- Create: `tests/.../Harness/RuleAttribute.cs`
- Test: `tests/.../Harness/XmlEquivalenceTests.cs`, `tests/.../Harness/RuleCoverageTests.cs`

**Interfaces:**
- Produces: `XmlEquivalence.AssertEquivalent(string expectedPath, Stream actual)`, which loads both with whitespace stripped, canonicalises them with `XmlDsigC14NTransform`, and on mismatch fails with the **first differing `<api id>` / `<topic id>`** plus a 3-line context diff. Not a 300 MB string dump.
- Produces: `FixtureCatalog.Cases(string transform) : IEnumerable<object[]>` yielding `(FixtureCase c)`, where `FixtureCase { string Name; string Dir; IReadOnlyDictionary<string,string> Args; string InputFile; string ExpectedFile; }`. Fixtures root: `../fixtures` relative to `migration/`, found by walking up from `AppContext.BaseDirectory`.
- Produces: our `params.json` format, used when real fixtures don't dictate another:
  ```json
  { "grouped": false,
    "cases": [ { "suffix": "", "ApplyVSDocModel": {"project":"","IncludeAllMembersTopic":"false"},
                 "AddFilenames": {"namingMethod":"Guid"}, "CreateVSToc": {"projectName":"Test"} } ] }
  ```
  A case's expected files are `<stage file><suffix>` (for example `toc.xml.membername`).

- [ ] **Step 0:** Add `[Rule("ID")]` (`AttributeUsage(Method, AllowMultiple=true)`) and `RuleCoverageTests.EveryRuleInRulesMdHasATest`, which parses `| ID |` rows from `../RULES.md` and reflects over the test assembly. It is expected to fail until the last port task is done.
- [ ] **Step 1:** Write `XmlEquivalenceTests`: `Equivalent_WhenOnlyAttributeOrderAndWhitespaceDiffer` and `NotEquivalent_WhenElementOrderDiffers`. The second asserts that the failure message contains the differing `id`.
- [ ] **Step 2:** Run `dotnet test` from `migration/`. Expected: compile failure (types missing).
- [ ] **Step 3:** Implement the scaffold, `XmlEquivalence` and `FixtureCatalog`. An empty fixtures dir yields no cases and the test still passes.
- [ ] **Step 4:** Run `dotnet build && dotnet test` from `migration/`. Expected: 2 passed.
- [ ] **Step 5:** Commit `chore: scaffold ProductionTransforms solution and fixture harness`.

### Task 2: XSLT oracle and fixtures

**Files:**
- Create: `migration/tools/XsltOracle/XsltOracle.csproj`, `Program.cs`, `DdueExtensions.cs`
- Create: `fixtures/{minimal,overloads,eii,versions,allmembers,derived,naming-membername,naming-hashed,toc-names}/reflection.org` + `params.json` + generated expected files
- Create: `LOG.md`

**Interfaces:**
- Produces: `XsltOracle <xslPath> <input> --out <file> [--arg n=v]…`. It mirrors `XslTransformCore` exactly: `XsltSettings(true,true)`, reader `IgnoreWhitespace=true`, writer `transform.OutputSettings`, same arg splitting.
- Produces: `XsltOracle fixture <fixtureDir>`, which runs the whole chain per `params.json` and writes every expected file.

- [ ] **Step 1:** In the oracle, load `AddFilenames.xsl` into an `XDocument`, **remove the `msxsl:script` element in memory**, and register `DdueExtensions` (`GetFileName(string id, string namingMethod)`, copied verbatim from the script, with `GetHashCode()` swapped for `NetFxStringHash.Compute` linked from the library source) via `XsltArgumentList.AddExtensionObject("urn:ddue-extensions", …)`. Use a new `DdueExtensions` instance per run.
- [ ] **Step 2:** Run the oracle on the other three stylesheets against `minimal/reflection.org`. Expected: it loads and produces output, which confirms that `msxsl:node-set` and `ms:string-compare` work on .NET 10. Any failure here is a finding for LOG.md.
- [ ] **Step 3:** Hand-write the `reflection.org` inputs from `Deploy/Schemas/Reflection/reflection.xsd` and the shapes in `TestCaseProject`. Each fixture targets one feature:
  - `minimal`: 1 namespace, class, ctor, property, enum (notopic).
  - `overloads`: overloaded methods, ctors, operators, extension methods, generic `` ` `` ids, inherited overloads (all-inherited case).
  - `eii`: explicit interface implementations, overloaded and single.
  - `versions`: elements with `versions/versions` groups and version attributes (signature sets, S7–S10).
  - `allmembers`: `IncludeAllMembersTopic=true`, plus a case with `False`.
  - `derived`: `derivedTypesLimit` set, one case with it unset.
  - `naming-*`: duplicate member names, `Overload:` dupes.
  - `toc-names`: assembly names longer than a small `maxProjectNameLength`, the root, rootGroup and namespaceGroup branches, and sort names that differ by case, `_` or `` ` ``.
- [ ] **Step 4:** Run `dotnet run --project tools/XsltOracle -- fixture ../fixtures/<each>`. Expected: all expected files written. Inspect each by eye for the feature it targets.
- [ ] **Step 5:** Commit `test: add XSLT oracle and synthetic fixtures` (generated files included, so the tests don't need the oracle).

### Task 3: XPath value semantics helper

**Files:**
- Create: `src/.../Xslt/XPath.cs`, `src/.../Xslt/XsltSortComparer.cs`, `src/.../Xslt/DocOrder.cs`
- Test: `tests/.../Xslt/XPathTests.cs`

**Interfaces:**
- Produces `static class XPath`:
  - `double Number(string? s)` (NaN for empty or non-numeric; allows leading/trailing whitespace, no exponent, no leading `+`)
  - `string NormalizeSpace(string? s)`
  - `string Substring(string s, double start)`
  - `string Substring(string s, double start, double length)`
  - `string SubstringBefore(string s, string pat)` and `string SubstringAfter(string s, string pat)` (empty when not found)
  - `string Translate(string s, string from, string to)`
  - `int StringCompare(string a, string b)` (for `ms:string-compare`)
  - `bool GreaterThan(double a, double b)` (NaN is false)
- Produces `XsltSortComparer.Text` and `XsltSortComparer.Number`.
- Produces `readonly record struct DocOrder(int Api, int Child) : IComparable<DocOrder>`. An `<api>` node is `(n, 0)` and its k-th `elements/element` child is `(n, k+1)`.

- [ ] **Step 1:** Write `XPathTests` with these assertions:
  - `Substring("abcdef", 248.5)` behaves like start 249
  - `Substring("12345", 1.5, 2.6)` is `"234"` (XPath spec example)
  - `Substring("12345", 0, 3)` is `"12"`
  - `Number("")` is NaN, and `Number(" 10 ")` is 10
  - `GreaterThan(5, Number(""))` is false
  - `NormalizeSpace("  a \t b ")` is `"a b"`
  - `SubstringAfter("M:A.B(x)", "(")` is `"x)"`
  - `Number` sort puts NaN before numbers
- [ ] **Step 2:** Run `dotnet test --filter XPathTests`. Expected: FAIL (types missing).
- [ ] **Step 3:** Implement per XPath 1.0 §4.2 and §4.4. `XsltSortComparer.Text` matches whatever the Task 2 oracle shows for the `toc-names` case-/punctuation-ordering fixture. Log the chosen culture and options in LOG.md.
- [ ] **Step 4:** Run the same filter. Expected: PASS.
- [ ] **Step 5:** Commit `feat: XPath 1.0 value semantics helpers`.

### Task 4: ReflectionToManifest

**Files:**
- Create: `src/.../ReflectionToManifest/ReflectionToManifestTransform.cs`, `src/.../ReflectionSource.cs`, `src/.../OutputSettings.cs`, `src/.../Transforms.cs` (public facade)
- Test: `tests/.../ReflectionToManifestTests.cs`

**Interfaces:**
- Produces the input abstraction used by all transforms. It is re-openable because the two-pass transforms read the input twice; a single `XmlReader` or `XDocument` can't do that without buffering the whole file:
  ```csharp
  public sealed class ReflectionSource {
    public static ReflectionSource FromFile(string path);
    public static ReflectionSource FromStreamFactory(Func<Stream> open);
    internal XmlReader OpenReader();   // IgnoreWhitespace=true, DtdProcessing=Prohibit, CloseInput=true
  }
  ```
- Produces `OutputSettings.Create() : XmlWriterSettings`, matching `xsl:output indent="yes" encoding="UTF-8"` as `XslCompiledTransform` emits it (UTF-8 with BOM, XML declaration, 2-space indent).
- Produces the public facade, one entry point per stylesheet, all following the same pattern:
  ```csharp
  public static class Transforms {
    public static void ReflectionToManifest(ReflectionSource input, Stream output);
    public static void AddFilenames(ReflectionSource input, Stream output, AddFilenamesOptions options);
    public static void CreateVSToc(ReflectionSource input, Stream output, CreateVSTocOptions options);
    public static void ApplyVSDocModel(ReflectionSource input, Stream output, ApplyVSDocModelOptions options);
  }
  ```

- [ ] **Step 1:** Write `[Theory][MemberData(Cases, "ReflectionToManifest")] Manifest_MatchesFixture(FixtureCase c)`. It feeds `reflection.xml` in and asserts equivalence with `manifest.xml`. Also write `Manifest_SkipsNotopicApis_KeepsDocumentOrder` on an inline 3-api document.
- [ ] **Step 2:** Run `dotnet test --filter ReflectionToManifest`. Expected: FAIL.
- [ ] **Step 3:** Implement as a single streaming pass: read each `/reflection/apis/api`, write `<topic id type="API"/>` unless `topicdata/@notopic` exists. The attribute only has to be present; its value doesn't matter.
- [ ] **Step 4:** Run the same filter. Expected: PASS for every fixture.
- [ ] **Step 5:** Commit `feat: port ReflectionToManifest.xsl`.

### Task 5: AddFilenames

**Files:**
- Create: `src/.../AddFilenames/AddFilenamesOptions.cs`, `FileNameGenerator.cs`, `NetFxStringHash.cs`, `AddFilenamesTransform.cs`
- Test: `tests/.../AddFilenamesTests.cs`

**Interfaces:**
- Produces `enum NamingMethod { Guid, MemberName, HashedMemberName, Unrecognized }` and `AddFilenamesOptions { NamingMethod NamingMethod = Guid; TextWriter Log = Console.Out; static AddFilenamesOptions FromXsltArgs(IReadOnlyDictionary<string,string>) }`.
- Produces `FileNameGenerator(NamingMethod)` with `string GetFileName(string id)`, and `NetFxStringHash.Compute(string) : int` (the Framework 64-bit, non-randomised algorithm).

- [ ] **Step 1:** Write these tests:
  - `Theory Filenames_MatchFixture` (input `reflection.nofilenames`, expected `reflection.xml`)
  - `Guid_IsMd5OfUtf8Id_AsGuidString` (fixture-backed value for `T:Test.Class1`, copied from the oracle output)
  - `MemberName_ReplacesInvalidChars_AndSuffixesDuplicates_InDocumentOrder` (`M:A.B(System.Int32)` and `M:A.B(System.String)` give `M_A_B` and `M_A_B_1`)
  - `OverloadIds_AreNeverSuffixed`
  - `Unrecognized_PassesThroughWithoutReplacement` (`"guid"` gives `M:A.B`)
  - `DuplicateLogged_WithOriginalMessage`
  - `TwoRuns_ProduceIdenticalOutput` (state is per run, S14)
  - `NetFxStringHash_KnownVectors`: vectors from a real HashedMemberName fixture if supplied; **otherwise mark it `Skip = "needs .NET Framework vectors"` and flag it in NOTES.md**
- [ ] **Step 2:** Run `dotnet test --filter AddFilenames`. Expected: FAIL.
- [ ] **Step 3:** Implement the streaming pass. Copy the root attributes and `assemblies` verbatim. For each api, copy its attributes and children, then append `<file name=…/>`. `FileNameGenerator` is a line-for-line port of the script, and the regex is `[ :.`#<>*?|]`. Guid mode uses `MD5.HashData(Encoding.UTF8.GetBytes(id))` with `new Guid(bytes).ToString()`.
- [ ] **Step 4:** Run the same filter. Expected: PASS, apart from the explicitly skipped vector test if there are no real vectors.
- [ ] **Step 5:** Commit `feat: port AddFilenames.xsl including embedded script`.

### Task 6: CreateVSToc

**Files:**
- Create: `src/.../CreateVSToc/CreateVSTocOptions.cs`, `TocIndex.cs`, `CreateVSTocTransform.cs`
- Test: `tests/.../CreateVSTocTests.cs`

**Interfaces:**
- Produces `CreateVSTocOptions { string ProjectName = ""; double MaxProjectNameLength = 499; static FromXsltArgs(...) }`. `MaxProjectNameLength` uses `XPath.Number`, so a non-numeric value gives NaN and names are never shortened.
- `TocIndex` (pass 1) stores, per api: `Id`, `DocOrder`, `ApiGroup`, `TopicGroup`, `Subgroup`, `Name`, `EiiName`, `FileName`, `Assembly`, `TypeTopicId`, `AllMembersTopicId`, `ElementApis` (list in order), `HasTopicdataApi`, and `Dictionary<string, TocApi>` by id. Where an id appears more than once, `key()` returns all of them in document order, so store `List<TocApi>`.

- [ ] **Step 1:** Write these tests:
  - `Theory Toc_MatchesFixture` (input `reflection.xml`, expected `toc.xml`)
  - `ComponentName_ShortenedWithXPathRounding` (max length 10, 12-char name; the expected value is from the oracle and recorded in the test)
  - `RootSelection_FollowsChoosePriority` (apidata root > topicdata root > rootGroup > namespace > type > member)
  - `EmptyProjectName_NoPrefix`
- [ ] **Step 2:** Run `dotnet test --filter CreateVSToc`. Expected: FAIL.
- [ ] **Step 3:** Implement the templates as methods: `WriteRoot`, `WriteNamespaceGroup`, `WriteNamespace`, `WriteType`, `AddMemberListTopics`, `AddMemberListTree`, `AddMember` (recursive), `GetComponentName`. Keep the template name in an XML doc comment on each method. In `AddMemberListTopics`, the `key('index', key(...)/elements/*[…]/@api)[…]` results are in **document order** (not element order), while `AddMember` walks the elements in **element order** (see the stylesheet comment at line 192).
- [ ] **Step 4:** Run the same filter. Expected: PASS.
- [ ] **Step 5:** Commit `feat: port CreateVSToc.xsl`.

### Task 7: ApplyVSDocModel index and member/namespace nodes

**Files:**
- Create: `src/.../ApplyVSDocModel/ApplyVSDocModelOptions.cs`, `ApiIndex.cs`, `ApiRecord.cs`, `ApplyVSDocModelTransform.cs`, `LibraryData.cs`, `MemberNodes.cs`
- Test: `tests/.../ApplyVSDocModel/MemberNodeTests.cs`

**Interfaces:**
- Produces `ApplyVSDocModelOptions { string Project = ""; bool IncludeAllMembersTopic = false; double DerivedTypesLimit = double.NaN; static FromXsltArgs(...) }`, with S2–S4.
- Produces `ApiIndex` (pass 1). It holds the assemblies as `XElement` (small), and an `ApiRecord` per api with: `Id`, `DocOrder`, `Group`, `Subgroup`, `SubsubgroupOrNull`, `Name`, `IsEii`, `EiiTypeId`, `ContainingTypeId`, `ParameterCount`, `FirstParamFirstTypeId`, `ReturnFirstTypeId`, `HasReturns`, `IsPrivate`, `IsVirtual`, `TemplatesCount`, `VersionGroups` (`versions/versions/@name` in order), `Containers` (`XElement`, needed for copy-of), `Elements` (list of `ElementRef { DocOrder; Api; XElement Node }`), `DescendentCount`. It does **not** keep `attributes`, `family` subtrees or doc text, which is what keeps memory bounded. `ApiIndex.Key(string id)` returns records in document order.
- Produces `INode` (implemented by `ApiRecord` and `ElementRef`), the XSLT "api-or-element" node, exposing `IdOrApi`, `DocOrder`, and the apidata/proceduredata accessors that S5 unions need.

- [ ] **Step 1:** Write these tests:
  - `Theory MemberAndNamespaceApis_MatchFixture`, comparing only `api[apidata/@group!='type']` and not `Overload:`/list ids via an `XmlEquivalence` filter overload (add `Func<XElement,bool>` there)
  - `EnumMember_GetsNotopic`
  - `EiiMember_GetsEiiName`
  - `Library_VersionPrefersInformational_ThenFileVersion_ThenAssembly`
  - `Library_NoAptcaOnlyForMembers`
  - `ProjectTopic_OnlyWhenNormalizedProjectNonEmpty`
- [ ] **Step 2:** Run `dotnet test --filter MemberNode`. Expected: FAIL.
- [ ] **Step 3:** Implement pass 1 and the pass-2 loop: copy assemblies, then dispatch per api on group (type goes to a stub that writes `UpdateTypeApiNode` only), then `projectTopic`. Implement `updateApiNode`, `addLibraryAssemblyData`, `RemoveParametersFromId`, `GetSignature`, `overloadId`, `eiiOverloadId`, and the single-version path of `GetSignatureSet`/`WriteElementNode`. The overload attribute needs the signature set count, so `GetSignatureSet` returns `IReadOnlyList<XElement>` (the RTF) here.
- [ ] **Step 4:** Run the same filter. Expected: PASS.
- [ ] **Step 5:** Commit `feat: ApplyVSDocModel index, member and namespace nodes`.

### Task 8: ApplyVSDocModel type, list, overload and version topics

**Files:**
- Create: `src/.../ApplyVSDocModel/TypeNodes.cs`, `MemberLists.cs`, `OverloadTopics.cs`, `SignatureSets.cs`
- Test: `tests/.../ApplyVSDocModel/ApplyVSDocModelFixtureTests.cs`, `SignatureSetTests.cs`

**Interfaces:**
- Consumes: `ApiIndex`, `INode`, `XPath`, `XsltSortComparer` from Tasks 3 and 7.
- Produces: `SignatureSets.Get(IReadOnlyList<INode> overloadSet, string typeId, string? apidataName) : IReadOnlyList<XElement>`, the full port including `removeElementsOfSameVersion`, `nonPrimaryVersionElements`, `GetSignatureWithLatestVersion` and `IsLatestVersion`.

- [ ] **Step 1:** Write these tests:
  - `Theory ApplyVSDocModel_MatchesFixture` (whole doc: input `reflection.org`, expected `reflection.ungrouped`, every case)
  - `SignatureSet_SortsByParamCountThenFirstParamTypeName`
  - `SignatureSet_PrimaryIsLatestOfFirstVersionGroup` (`versions` fixture)
  - `SignatureSet_InlineElementsDroppedBySameVersionFilter` (S9)
  - `Extension_OverloadsMarkedNotGrouped`
  - `AllInherited_NoOverloadTopic`
  - `DerivedTypes_OnlyWhenCountExceedsLimit_NeverWhenUnset`
  - `AllMembers_CapitalFalseStillEnables` (S2)
- [ ] **Step 2:** Run `dotnet test --filter ApplyVSDocModel`. Expected: FAIL.
- [ ] **Step 3:** Implement in this order and run the filter after each: `UpdateTypeApiNode` (family/derived, elements); derived types and all members; `AddMemberlistAPI` × 7 in the stylesheet's order (Methods, Operators, Properties, Events, Fields, AttachedProperties, AttachedEvents); `memberListElements`; `overloadTopics`; multi-version signature sets. Bring in S5–S10 exactly as tabled. Where the oracle and a straightforward reading disagree (S7), the oracle wins, and the case goes in LOG.md.
- [ ] **Step 4:** Run `dotnet test`. Expected: every test passes.
- [ ] **Step 5:** Commit in several logical parts: `feat: ApplyVSDocModel type node and list topics`, `feat: ApplyVSDocModel overload topics`, `feat: ApplyVSDocModel version signature sets`.

### Task 9: Console tool and pipeline

**Files:**
- Create: `src/ProductionTransform/Program.cs`, `src/ProductionTransform/CommandLine.cs`
- Test: `tests/.../Cli/CommandLineTests.cs`, `tests/.../Cli/PipelineTests.cs`

**Interfaces:**
- Consumes: `Transforms.*` and every `*Options.FromXsltArgs`.
- Produces: `ProductionTransform <transform> <input.xml> --out <output> [--arg name=value …]`. The transform name is case-insensitive. For `pipeline`, `--out` is a **directory** that receives `reflection.ungrouped`, `reflection.nofilenames` (identical, since grouping is skipped), `reflection.xml`, `manifest.xml` and `toc.xml`. Each `--arg` is routed to the stage that declares that param name, the way `XslTransform` would pass all args to a stylesheet that ignores the unknown ones. Exit code 0 on success and 1 on error, with `XslTransform`-style messages, including the FIPS hint if MD5 throws.

- [ ] **Step 1:** Write these tests:
  - `Args_SplitOnEquals_IgnoreMalformed` (`a=b=c` is ignored)
  - `UnknownTransform_Exit1`
  - `Theory Pipeline_MatchesFixture`, which runs `Program.Main` in-process with a temp dir. When `params.json` has `grouped: true`, it runs the stages separately and feeds the fixture's `reflection.nofilenames` into AddFilenames, because grouping is out of scope.
- [ ] **Step 2:** Run `dotnet test --filter Cli`. Expected: FAIL.
- [ ] **Step 3:** Implement with no CLI library, just a hand-rolled parser (it's small, and it keeps the clean-machine build free of dependencies).
- [ ] **Step 4:** Run `dotnet test`, then `dotnet run --project src/ProductionTransform -- pipeline ../fixtures/overloads/reflection.org --out /tmp/x --arg namingMethod=Guid`. Expected: all tests pass and 5 files are written.
- [ ] **Step 5:** Commit `feat: ProductionTransform console tool and pipeline`.

### Task 10: Scale and cross-platform verification

**Files:**
- Create: `tests/.../Perf/SyntheticReflectionGenerator.cs`, `tests/.../Perf/LargeInputTests.cs`

- [ ] **Step 1:** Write `[Trait("Category","Perf")] LargeInput_PeakMemoryBounded`. It generates a ~300 MB `reflection.org` (namespaces × types × overloaded members) to a temp file, runs `pipeline` **out of process**, and asserts the peak working set is under 1.5 GB. Record the actual numbers and the input-file-to-index ratio in LOG.md. Also time the oracle's `XslCompiledTransform` on the same file as a baseline for NOTES.md.
- [ ] **Step 2:** Run `dotnet test --filter Category=Perf`. If it fails, profile the `ApiIndex` record size before changing the architecture.
- [ ] **Step 3:** Run the full suite on Linux: `docker run --rm -v "$PWD/..":/w -w /w/migration mcr.microsoft.com/dotnet/sdk:10.0 dotnet test`. Expected: same results as macOS. A sort-order difference here means S11 is culture- or ICU-dependent; fix it in `XsltSortComparer` only.
- [ ] **Step 4:** Commit `test: large-input memory test and Linux verification`.

### Task 11: NOTES.md

**Files:**
- Create: `migration/NOTES.md`

- [ ] **Step 1:** Write the sections the spec requires, drawing on LOG.md:
  1. **Construct mapping:**
     - template becomes a method
     - `apply-templates` with predicate dispatch becomes a `switch` on group
     - `xsl:key` becomes the pass-1 index
     - unions and doc order become `DocOrder`
     - RTF / `msxsl:node-set` become `List<XElement>`
     - `copy-of` becomes `XElement.WriteTo`
     - named-template params become method params
     - `xsl:sort` becomes `XsltSortComparer`
     - the embedded script becomes `FileNameGenerator`
  2. **Surprising, ambiguous or buggy behaviour:** the S-table with "kept" or "changed" and evidence for each.
  3. **Memory approach and measurements:** the pass-1 index, plus the Task 10 numbers.
  4. **What to do differently for an estate of about 200 templates:**
     - inventory stylesheets automatically (templates, keys, params, extension functions) to rank them by risk
     - make the oracle-plus-C14N harness the first deliverable
     - generate inputs with property-based fuzzing from the XSD and diff them against the oracle
     - share the `XPath` helper library
     - split work per stylesheet behind the facade
     - ask which quirks are actually relied on downstream
  5. **Known gaps:** synthetic vs real fixtures, and whether the NetFx hash is verified.
- [ ] **Step 2:** Final verification. From a clean clone, run `cd migration && dotnet build && dotnet test` on macOS and in the Linux container. Expected: 0 failures, and only documented skips.
- [ ] **Step 3:** Commit `docs: migration NOTES`.

---

## Review Focus

1. **Sort collation across OSes (S11).** Type and member names that differ only in case, `_` or `` ` `` must sort the same on Linux (ICU) as in the Windows-captured fixtures. Covered by the `toc-names` fixture plus the Linux run in Task 10, Step 3.
2. **HashedMemberName file names (S16).** These must equal .NET Framework 64-bit `String.GetHashCode`. The oracle can't prove this, so it needs vectors from a real fixture. Covered by `NetFxStringHash_KnownVectors` in Task 5; it's visibly skipped, not silently passing, until vectors exist.
3. **Repeated runs in one process (S14).** Two library calls, or the `pipeline` command, must give the same file names as separate `XslTransform.exe` runs. Covered by `TwoRuns_ProduceIdenticalOutput` in Task 5.
4. **Empty, missing or odd parameters (S2–S4, S12, S15).** `IncludeAllMembersTopic=False`, unset `derivedTypesLimit`, whitespace-only `project`, non-numeric `maxProjectNameLength` and `namingMethod=guid` must all behave exactly like XSLT. Covered by tests in Tasks 5, 6 and 8.
5. **Several-hundred-MB input.** It has to complete with bounded memory, not load the whole file the way `XPathDocument` does. Covered by `LargeInput_PeakMemoryBounded` in Task 10.
