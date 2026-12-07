# Branch catalogue: SHFB production XSLTs

This file lists every decision point in the four stylesheets in `SHFB/Source/XslTransform/ProductionTransforms/`. Each one gets a rule ID. The C# port must reproduce every rule, and the test project enforces that every ID below is covered by at least one test tagged `[Rule("ID")]` (`RuleCoverageTests`).

- Line numbers refer to the stylesheet files at submodule commit `84082c38`.
- "Doc order" means XPath document order of the *input* document.
- "First" means first in doc order unless stated otherwise.
- Behaviour marked **quirk** is kept deliberately; NOTES.md discusses each one.
- Behaviour marked **dead** cannot be reached with any input. It is listed so that nobody "fixes" it, and its test proves that it can't be reached.

Gap that applies to every rule: the expected outputs come from `XslCompiledTransform` on **.NET 10**, not from the .NET Framework 4.7.2 that SHFB really uses. The rules most exposed to that difference are tagged **[netfx]**.

## Engine-level rules (all stylesheets)

| ID | Rule |
|---|---|
| ENG-1 | The input is read with `IgnoreWhitespace=true`, so whitespace-only text nodes never reach the stylesheet. |
| ENG-2 | Parameters arrive as strings (`XsltArgumentList.AddParam`). An unset parameter takes its `select` default, or the empty string if it has none. |
| ENG-3 | `--arg` values are split on `=`. A pair that doesn't split into exactly 2 parts is silently ignored. Unknown parameter names are ignored. A repeated name: the last `AddParam` throws in .NET, so the transform fails. |
| ENG-4 | Template conflict: when several templates with equal priority match a node, the **last** one in the stylesheet wins. A node that no template matches gets the built-in rule (recurse into children; text nodes are copied to the output). |
| ENG-5 | `xsl:sort` with text data-type uses the culture-sensitive comparison of the current culture, ascending, and is stable. Number data-type sorts NaN first. **[netfx]** |
| ENG-6 | A comparison between a node-set and a string is true if **any** node's value matches. A comparison between a number and an empty node-set or `''` yields NaN, which is false. |

## ReflectionToManifest.xsl (RTM)

| ID | Line | Rule |
|---|---|---|
| RTM-1 | 8 | The output root is always `<topics>`, even when there are no apis. |
| RTM-2 | 9–13 | Each `/reflection/apis/api` in doc order produces `<topic id="{@id}" type="API"/>`. |
| RTM-3 | 10 | An api that has a `topicdata/@notopic` attribute is skipped. Only the attribute's presence matters; its value is ignored. |
| RTM-4 | 5 | The `xsl:key` is declared but never used. It has no output effect. |

## AddFilenames.xsl (AF)

| ID | Line | Rule |
|---|---|---|
| AF-1 | 96–102 | Output `<reflection>` copies the root's attributes and `/reflection/assemblies` verbatim. Any other root children, and the attributes on `<apis>`, are dropped. |
| AF-2 | 104–110 | Each api becomes `<api>` with its attributes and **element** children copied, then `<file name=…/>` appended. Text children of `<api>` are dropped. |
| AF-3 | 8 | `namingMethod` defaults to `Guid`. The comparison is case-sensitive. |
| AF-4 | 36–46 | `Guid`: the name is `new Guid(MD5(UTF-8 bytes of id)).ToString()`, lowercase with hyphens. There is **no** de-duplication and the name is not recorded in the set. |
| AF-5 | 50–53 | Any non-Guid method truncates the id at the first `(`. |
| AF-6 | 56–59 | `MemberName`: characters in `[ :.`#<>*?\|]` become `_`. Both the base name and the candidate name use the replaced string. |
| AF-7 | 65–67 | `HashedMemberName`: candidate = `GetHashCode()` of the current candidate, formatted `{0:X}`. The hash is recomputed on every loop iteration, including on the suffixed name. **[netfx]**: the hash is the .NET Framework 64-bit `String.GetHashCode`. |
| AF-8 | 56–59 | Any other value (e.g. `guid`, `memberName`, empty) is the pass-through branch: truncated id, no replacement, no hash. **quirk** |
| AF-9 | 71–81 | Duplicate candidate (ordinal, case-sensitive set) with a non-`Overload:` id: idx++ and candidate = `{base}_{idx}`, where base is the replaced or truncated name, never the hash. Repeat until the candidate is unique. |
| AF-10 | 76–77 | Duplicate candidate whose id starts with `Overload:`: accepted as is, so two topics share a file name. **quirk** |
| AF-11 | 85–86 | When idx ≠ 0, write `    Unique name {newName} generated for {id}` to stdout. |
| AF-12 | 22, 88 | The set of names is **static**: it persists for the life of the process across transform calls. In `XslTransform.exe` that means one run. In the port, the state is per transform invocation. |
| AF-13 | 104 | Names are generated in api doc order, which decides which duplicate gets which suffix. |
| AF-14 | 2–6 | There is no `exclude-result-prefixes`, so the literal result elements carry the stylesheet's namespace nodes, and the output root declares `xmlns:msxsl="urn:schemas-microsoft-com:xslt"` and `xmlns:ddue="urn:ddue-extensions"`. They are significant under C14N. **quirk** (found by the oracle) |

## CreateVSToc.xsl (TOC)

| ID | Line | Rule |
|---|---|---|
| TOC-1 | 4, 8–12 | `projectPrefix` = `projectName + "_"` when `projectName` is non-empty, else `""`. |
| TOC-2 | 5–7 | `maxProjectNameLength` = `number(param)`, default 499. `leftLength = max div 2 - 1` and `rightLength = max - leftLength - 2`, both possibly fractional. |
| TOC-3 | 19–21 | Root choice 1: any api with `apidata/@group='root'` → apply templates to those, in doc order. |
| TOC-4 | 22–24 | Root choice 2: else any `topicdata/@group='root'` → apply to those, in doc order. |
| TOC-5 | 25–27 | Root choice 3: else any `topicdata/@group='rootGroup'` → apply to those, in doc order. |
| TOC-6 | 28–32 | Root choice 4: else any `apidata/@group='namespace'` → apply to those, sorted by `apidata/@name`. |
| TOC-7 | 33–37 | Root choice 5: else any `apidata/@group='type'` → apply to types that **also** have `topicdata[@group='api']`, sorted by `@id`. That can be none. **quirk** |
| TOC-8 | 38–42 | Root choice 6: else apply to `apidata/@group='member'` apis, sorted by `@id`. |
| TOC-9 | 47–53 | Root template (`apidata` or `topicdata` group `root`): `<topic id project="{projectName}" file="{file/@name}">`. Its children are `key(elements/element/@api)` (doc order, de-duplicated) sorted by `apidata/@name`. |
| TOC-10 | 56–60 | rootGroup template: no topic of its own; children as in TOC-9. |
| TOC-11 | 63–69 | namespaceGroup template: `<topic project="{projectName}_NamespaceGroup">`, children sorted by `apidata/@name`. |
| TOC-12 | 72–78 | namespace template: `<topic project="{projectName}_Namespaces">`, children sorted by `@id`. |
| TOC-13 | 81–95 | `GetComponentName`: when `string-length(name) >= max`, the name becomes `substring(name,1,leftLength)` + `_` + `substring(name, len - rightLength)`, using XPath rounding (round half up, NaN → empty). Otherwise it is unchanged, which includes max = NaN. |
| TOC-14 | 98–106 | Type template (`apidata/@group='type'` and `topicdata/@group='api'`): `<topic project="{GetComponentName(prefix + first containers/library/@assembly)}">` + AddMemberListTopics. |
| TOC-15 | 120 | AddMemberListTopics adds children only for `apidata/@subgroup` `class`, `structure` or `interface`. Enumerations and delegates get none. |
| TOC-16 | 122–124 | All-members topic: for each `key(topicdata/@allMembersTopicId)`, a leaf `<topic>` with the **type's** component name. |
| TOC-17 | 128–135 | Constructors when `topicdata/@allMembersTopicId` exists: `key(key(allMembersId)/elements/*[declared]/@api)[apidata/@subgroup='constructor']` in **doc order** → AddMember. |
| TOC-18 | 137–143 | Constructors otherwise: the same, using the type's own `elements/*`. |
| TOC-19 | 112, 129 | "Declared" means `starts-with(substring-after(@api, ':'), substring(typeId, 3) + '.')`. |
| TOC-20 | 147–180 | List topics in this order: Properties, Methods, Events, Operators, Fields, AttachedProperties, AttachedEvents. Each one is `key('<Kind>.' + typeId)` → AddMemberListTree. This order differs from ApplyVSDocModel. **quirk** |
| TOC-21 | 185–203 | AddMemberListTree: component name from the list api's own library, declared prefix from `topicdata/@typeTopicId`. The children are `key(elements/*[declared]/@api)`, sorted by `(topicdata/@eiiName \| apidata/@name)`, the first of the two in doc order, so `eiiName` when present, then AddMember. |
| TOC-22 | 205–223 | AddMember: `<topic project="{component name of the member's own library}">`, then recurse over `elements/*[declared]` in **element order**, and `key(@api)` for each. |
| TOC-23 | 227–229 | Member template: `<topic project="{projectName}">` (no component name, no children). |
| TOC-24 | ENG-4 | An api reached by apply-templates that no template matches (e.g. a type without `topicdata/@group='api'`) gets the built-in rule and its descendant text is emitted. **quirk** |
| TOC-25 | ENG-4 | An api that matches two templates (e.g. `apidata/@group='namespace'` with `topicdata/@group='root'`) uses the later template in the stylesheet. |
| TOC-26 | key | A `key()` lookup of an id that doesn't exist contributes nothing. When an id appears on several apis, all of them are returned in doc order. |

## ApplyVSDocModel.xsl (AVD)

### Top level

| ID | Line | Rule |
|---|---|---|
| AVD-1 | 19–28 | Output `<reflection>` (root attributes **not** copied) containing a verbatim copy of `/reflection/assemblies`, then `<apis>`. |
| AVD-2 | 30–37 | Each api child of `<apis>` is processed in doc order. The project topic comes after all apis. |
| AVD-3 | 33, 1127–1136 | When `normalize-space(project)` is non-empty, the output gets `<api id="R:{project}">`, built from the raw project value, `<topicdata group="root"/>`, and `<elements>` with an `<element api>` per `apidata/@group='namespace'` api in doc order. |
| AVD-5 | 2–4 | `exclude-result-prefixes="ms"` excludes the namespace URI, and `msxsl` is bound to the same URI, so the output has no namespace declarations. (found by the oracle) |
| AVD-4 | 41–47, 287 | Dispatch: type apis use the type template; every other api, member or namespace or unknown, uses `updateApiNode`. |

### updateApiNode (UAN)

| ID | Line | Rule |
|---|---|---|
| UAN-1 | 65–77 | `<api>` with copied attributes, then `<topicdata group="api">`. |
| UAN-2 | 68–71 | `notopic=""` when any `key(containers/type/@api)` has `apidata/@subgroup='enumeration'`. |
| UAN-3 | 72–76 | When `proceduredata/@eii='true'`: `eiiName = name of the first key(implements/member/type/@api) + '.' + apidata/@name`. A missing interface api gives `.Name`. |
| UAN-4 | 80–89 | `containers` is rebuilt as each `library` → ALD(addNoAptca), then all `namespace`, then all `type`. Its other children are dropped and the order is normalised. |
| UAN-5 | 91–93, 170–172 | `memberdata` keeps its attributes and child elements. It may gain an `overload` attribute, inserted before the children. |
| UAN-6 | 97 | `apidata/@subgroup='field'` never gets `overload`. |
| UAN-7 | 98–135 | EII members (any `proceduredata/@eii='true'`). The overload set is the siblings from `key(typeId)/elements`: for each `element` without `apidata`, its key lookup; plus each inline `element[apidata]`. A sibling joins the set when it is EII, has the same EII interface (any-match), the same name and subgroup, and the same subsubgroup or both empty. When GSS yields more than one element, `overload = eiiOverloadId(containingType, idWithoutParams, containingTypeName)`. |
| UAN-8 | 137–168 | Non-EII members: the same, with `not(proceduredata/@eii='true')`. When GSS yields more than one element, `overload = overloadId(typeId, name, subgroup, subsubgroup)`. |
| UAN-9 | 174–176 | Every other child, including an existing `topicdata`, is copied verbatim, in its original position. **quirk**: an input `topicdata` duplicates the generated one. |
| UAN-10 | 60, 100 | A member with no `containers/type` has no siblings, so no overload. |

### addLibraryAssemblyData (ALD)

| ID | Line | Rule |
|---|---|---|
| ALD-1 | 255–256 | `<library>` with copied attributes. The original children are dropped. |
| ALD-2 | 257–262 | For each `/*/assemblies/assembly[@name=@assembly]` (0..n of them): `<assemblydata version=…>`. |
| ALD-3 | 262–264 | When `AssemblyInformationalVersionAttribute` has `argument/value`, its first value is the version. |
| ALD-4 | 266–271 | Else when `AssemblyFileVersionAttribute` has `argument/value`, the version is `assemblydata/@version + " (" + fileVersion + ")"`. |
| ALD-5 | 272–274 | Else the version is `assemblydata/@version`. |
| ALD-6 | 279–281 | `<noAptca/>` only when `addNoAptca='true'` (member/namespace path only) and the matching assembly (or no assembly at all) lacks `AllowPartiallyTrustedCallersAttribute`. |

### Type template (TT)

| ID | Line | Rule |
|---|---|---|
| TT-1 | 291–295 | `allMembersTopicId = 'AllMembers.' + id` when `IncludeAllMembersTopic != 'false'` (so `False` and empty count as true; **quirk**), the type has at least one child under `elements` (any element), and its subgroup isn't enumeration. Else empty. |
| TT-2 | 297–301 | `derivedTypesTopicId = 'DerivedTypes.' + id` when `count(family/descendents/*) > number(derivedTypesLimit)`. An unset or non-numeric limit is NaN, so the topic is never created. |
| TT-3 | 191–196 | Type node `topicdata`: `allMembersTopicId` attribute only when it is non-empty. |
| TT-4 | 203–205 | `elements` of an enumeration is copied verbatim. |
| TT-5 | 206–211 | `elements` of a non-enum type without an all-members topic: when it has `element` children → MLE (default members). Else it is dropped. |
| TT-6 | 201–213 | `elements` of a non-enum type **with** an all-members topic is dropped from the type node. |
| TT-7 | 215–234 | `family` with derivedTypesTopicId: copy `ancestors`, then `<descendents derivedTypes=…><type api=… ref="true"/></descendents>`. This applies even for enums. |
| TT-8 | 235–243 | Type `containers`: ALD without noAptca, then namespace, then type. |
| TT-9 | 244–246 | Every other child is copied, including `family` when there's no derived topic. |
| TT-10 | 310 | Enumerations stop after the type node: no extra topics. |
| TT-11 | 313–336 | DerivedTypes api: `topicdata name group="list" subgroup="DerivedTypeList" typeTopicId allMembersTopicId` (always present, can be empty); copies of `apidata`, `typedata`, `templates`; `<element api>` per `family/descendents/*`; containers via ALD. |
| TT-12 | 339–363 | AllMembers api: `topicdata name group="list" subgroup="members" typeTopicId`; copies; MLE over the type's `elements[element]`; containers, then `<type api=typeId/>`. |
| TT-13 | 367–415 | Then the 7 member-list topics in this order: Methods, Operators, Properties, Events, Fields, AttachedProperties, AttachedEvents. Then the overload topics. |

### AddMemberlistAPI (AML)

| ID | Line | Rule |
|---|---|---|
| AML-1 | 371–372 | Methods: members with `subgroup='method'` and not `subsubgroup='operator'`. Any other subsubgroup, such as extension, is included. |
| AML-2 | 908–909 | Others: with `subgroup` given, members of that subgroup with **no** subsubgroup. With `subsubgroup` given, members with that subsubgroup, of any subgroup. |
| AML-3 | 908, 371 | Members = key lookups of `element[not(apidata)]` ∪ inline `element[apidata]`, as a union in doc order. |
| AML-4 | 912 | No topic when the member set is empty. |
| AML-5 | 913–942 | `<api id="{Kind}.{typeId}">`, `topicdata name group="list" subgroup={Kind}`, plus `subsubgroup={Kind}` only for the subsubgroup-driven lists (Operators, AttachedProperties, AttachedEvents), then `typeTopicId`; copies; MLE(members); containers, `<type api/>`. |

### memberListElements (MLE)

| ID | Line | Rule |
|---|---|---|
| MLE-1 | 951–952 | `<elements>`, iterating members in doc order. An inline element whose `@api` equals a preceding-sibling `element/@api` is skipped. Api nodes are never skipped. |
| MLE-2 | 967–1014 | EII member: overload set (UAN-7 criteria) within `members`. Only the set's first member emits. One GSS element: copy it. Otherwise: `<element api="{eiiOverloadId}">` wrapping the GSS output. |
| MLE-3 | 1018–1022 | Field: WriteElementNode. Fields are never grouped. |
| MLE-4 | 1027–1035 | Other members: the overload set uses `not(string(proceduredata/@eii)='true')`, which differs from UAN-8 only when there are several `proceduredata`. |
| MLE-5 | 1055–1057 | One GSS element: copy it. |
| MLE-6 | 1060–1068 | Extension with several elements: each one is rebuilt with `overload="true"` added after its attributes. |
| MLE-7 | 1069–1081 | Otherwise: `<element api="{overloadId}">` wrapping the GSS output. |
| MLE-8 | 991, 1048 | A member without `apidata/@name` has an empty overload set, so it emits **nothing**. **quirk** |

### overloadTopics (OT)

| ID | Line | Rule |
|---|---|---|
| OT-1 | 448 | The member iteration and de-duplication are the same as MLE-1. |
| OT-2 | 480, 569 | Candidates: the overload set has more than one member, and the current member is first. |
| OT-3 | 493, 582 | No topic when GSS has fewer than 2 elements. |
| OT-4 | 495, 584 | No topic when no member of the set is declared: `starts-with(substring(@id,2), substring(typeId,2)+'.')`. Inline elements have no `@id`, so they are never declared. |
| OT-5 | 586 | No topic for `subsubgroup='extension'` (non-EII only). |
| OT-6 | 498–546, 589–641 | Topic: `<api id={eiiOverloadId \| overloadId}>`, `topicdata name group="list" subgroup="overload" memberSubgroup pseudo="true" allMembersTopicId`; copy of the current member's `apidata`; `<elements>` = GSS; containers from the first declared member (ALD, namespace, type). |
| OT-7 | 507–516, 600–611, 536–544, 631–639 | The `allInherited`/`parentTopicId` branch and the "no declared members" containers branch are **dead**: OT-4 has already excluded them. |

### GetSignatureSet and helpers (GSS)

| ID | Line | Rule |
|---|---|---|
| GSS-1 | 671–677 | Exactly one member: WriteElementNode. |
| GSS-2 | 678–680 | Zero members: empty output. |
| GSS-3 | 679–681 | Several members: iterate sorted by `count(parameters/parameter)` (number), then by `apidata/@name` of the first api found by `key(parameters/parameter[1]//type[1]/@api)` (see GSS-4). Ties keep doc order. |
| GSS-4 | 681 | The second sort key's id set is every `type` that is the first `type` child of its parent anywhere under the first parameter, including generic specialisations. The key result's first api in doc order supplies the name. When none is found, the key is empty. **quirk** |
| GSS-5 | 683–688 | `sameParamSignatureSet` = set members whose id (`@id\|@api`, first) contains the signature **and** has nothing after its *first* occurrence. **quirk**: when the signature also occurs earlier in the id, the member isn't matched. |
| GSS-6 | 690–691 | Filtered further to members whose first descendant `returns//type` has the same `@api`, or which both have no return type. |
| GSS-7 | 770–788 | removeElementsOfSameVersion: build the element set via WriteElementNode in doc order. `versionValue` = the 2nd attribute of the element (searched at any depth) whose `@api` equals the first member's `@id`. Keep the elements whose `@api` is that first id, or whose 2nd attribute is not equal to `versionValue` (an empty side compares false). Output **copies of the api nodes** `[@id=element/@api]`, so inline elements are dropped. **quirk** |
| GSS-8 | 698–700 | When there are more than 1 survivors: emit only if survivor #1 (by id) is the current member. |
| GSS-9 | 759–763 | When there is at most 1 survivor: WriteElementNode for the current member, so several members can emit when their versions collapse. **quirk** |
| GSS-10 | 709–727 | Primary id: the first id in `GetSignatureWithLatestVersion` for the current member's first `versions/versions/@name`. When that is empty, `(survivor1/@id \| context/@api)` (**quirk**: a union across trees; in practice it is survivor1/@id). |
| GSS-11 | 728–756 | For the survivor whose `@id`/`@api` equals the primary: `<element api={primary}>`; `signatureset=""` when there are non-primary elements; the attributes of the type's `elements/element[@api=primary]` (children not copied); then the non-primary elements. The `local-name()='element'` branch is **dead**, because the context is always an api copy. |
| GSS-12 | 790–836 | nonPrimaryVersionElements: for version groups 2 and 3 only (count > 1, count > 2) of the **survivor's** `versions/versions`: the latest id; when it is non-empty and not already used, WriteElementNode of that survivor. A 4th group onwards is ignored. **quirk** |
| GSS-13 | 838–867 | Latest version: an element with the group attribute is latest when no element in the set has `ms:string-compare(v, mine) = 1`. Ties: all of them are output as `id;id;`, and the first is taken. **[netfx]** |
| GSS-14 | 650–663 | WriteElementNode: an inline `element` copies itself. An api node copies `key(typeId)/elements/element[@api=@id]`, which is nothing when that type doesn't list it. |
| GSS-15 | 870–898 | GetSignature: the name is `ctor` for `.ctor`/`.cctor`; when it is private **and** virtual, `.` becomes `#`; else the name. Then: when `len(after '``') > len(after '(')`, `.name``tick`; else when there is a `(`, `.name(params`; else `.name`. |
| GSS-16 | 1091–1108 | overloadId: constructor → `Overload:{type}.#ctor`; operator subsubgroup → `Overload:{type}.op_{name}`; else `Overload:{type}.{name}`. Here `{type}` = `substring(typeId,3)`. |
| GSS-17 | 1110–1125 | eiiOverloadId: id without params, cut before the first `` `` `` when present; `Overload:{substring(typeId,3)}` + the part after the first `containingTypeName` (empty when that isn't found). |
| GSS-18 | 427–438 | RemoveParametersFromId: when `substring-after(id,'(')` is non-empty, cut before `(`; else keep the whole id. **quirk**: an id ending in `(` keeps it. |
