# Working log: decisions and findings

These are raw notes kept during the migration. They feed `migration/NOTES.md`.

## Setup

- 2026-12-07: There are no real fixtures and .NET Framework 4.7.2 can't be run here. Decision: build a rule catalogue (RULES.md), synthetic fixtures, and an oracle running on .NET 10. A gap is recorded for every [netfx] rule.
- `cases/shfb-xslt/reference/` is never opened (the task forbids later SHFB versions).
- `XslCompiledTransform` on .NET 10 loads and runs all four original stylesheets, including `msxsl:node-set` and `ms:string-compare`. Only AddFilenames' `msxsl:script` needs replacing, which the oracle does with an extension object.
- File-based `dotnet run x.cs` apps default to `PublishAot`, which breaks `XslCompiledTransform` (no dynamic code), so probes need `#:property PublishAot=false`.

## Engine behaviour probed (scratch probe of XslCompiledTransform, .NET 10, macOS/ICU)

| Probe | en-US | da-DK | Invariant |
|---|---|---|---|
| `xsl:sort` text over z,aa,B,a,A,b | a,A,aa,b,B,z | A,a,B,b,z,aa | a,A,aa,b,B,z |
| `ms:string-compare('a','B')` | -1 | -1 | -1 |
| `ms:string-compare('aa','z')` | -1 | **1** | -1 |
| `ms:string-compare('10.0','9.0')` | -1 | -1 | -1 |
| numeric sort of 10,x,2,'',-1 | x,'',-1,2,10 | same | same |
| `string-length('😀')` | 2 | | |

Conclusions:
- `xsl:sort` (no lang) and `ms:string-compare` both use **CurrentCulture** with default options. The port does the same, and the tests pin en-US.
- Version numbers are compared as culture strings, so "10.0" < "9.0". **quirk** (GSS-13): a 10.x version never counts as later than a 9.x one.
- NaN sorts first in numeric sorts.
- String functions count UTF-16 code units.

## Oracle observations on synthetic fixtures

- basic: a single extension method listed twice in a type's elements gets `overload="true"` and is output twice. Its overload set has 2 inline elements, `removeElementsOfSameVersion` drops inline elements, so 0 survive, and each member writes itself (GSS-9 + MLE-6).
- basic: Draw(Fx.Point) and Draw(Fx.Color) are sorted Color, Point, by the referenced type's name, not by document order (GSS-3/4).
- af-names: two `Overload:A.B.C` topics share the file name `Overload_A_B_C` (AF-10). `M:A.B.C_1` collides with the generated suffix `M_A_B_C_1` and becomes `M_A_B_C_1_1` (AF-9).
- toc-namespaces: `T:Zeta.Both` (apidata group namespace *and* type) shows up at the top level as a namespace candidate, but it is rendered by the type template (TOC-25). Text in an api that no template matches leaks into toc.xml as "builtin text" (TOC-24). XmlWriter indentation stops after that text node (mixed content); C14N ignores this.
- af-names: the AddFilenames output root declares `xmlns:msxsl` and `xmlns:ddue`. The stylesheet has no `exclude-result-prefixes`, so literal result elements carry the stylesheet's namespace nodes. C14N keeps namespace declarations, so the port must write them. Added as AF-14. ApplyVSDocModel's `exclude-result-prefixes="ms"` excludes the shared URI, which also covers `msxsl`, so its output has none (AVD-5). A reading of the XSLT alone missed this; the oracle diff caught it on the first run.
- AddFilenames streaming: `/reflection/assemblies` is copied before `<apis>`. A streaming port can't do that when an `<assemblies>` element follows `<apis>`, which real reflection files never do. The port throws `InvalidDataException` rather than write a different order.
- NetFxStringHash: `""` hashes to 371857150, which matches the commonly cited x64 .NET Framework value (from memory, unverified).
- CreateVSToc GetComponentName: the test is `>=`, so a name exactly `maxProjectNameLength` long is still rewritten. With max 12, `AAAAAAAAAAAA` becomes `AAAAA_AAAAAA`: same length, one character replaced by `_`. With max 0, everything becomes `_`. Kept.
- CreateVSToc port: a single index pass, then the templates run against the index. Template matching checks the patterns in reverse declaration order, which is how XslCompiledTransform resolves equal-priority conflicts. An unmatched api keeps only its descendant text, for the built-in template.
