# Task: migrate the SHFB production XSLT transforms to .NET 10 C#

## Background

You are working on a snapshot of Sandcastle Help File Builder (SHFB), an open-source .NET Framework 4.7.2 tool that generates API documentation. Part of the build is a data-conversion pipeline. It takes a *reflection* XML file that describes the APIs in a set of assemblies and passes it through a chain of XSLT 1.0 stylesheets. The stylesheets enrich and restructure the data and produce the intermediate files that later build steps use.

The goal is to replace that XSLT pipeline with typed C# code on .NET 10. The new code must produce output that is equivalent to the original. We are using this as a model for migrating a much larger XSLT estate, so how you approach the work counts as much as the result.

## Scope

The scope is the four stylesheets in `SHFB/Source/XslTransform/ProductionTransforms/`. Together they contain 37 templates and about 1,500 lines:

| Stylesheet | Templates | Input → output | Parameters |
|---|---|---|---|
| `ApplyVSDocModel.xsl` | 23 | raw reflection data → reflection data with the document model applied (overload groups, member list topics, derived-type topics, etc.) | `project`, `IncludeAllMembersTopic` (default `'false'`), `derivedTypesLimit` |
| `AddFilenames.xsl` | 2 | reflection data → reflection data with a `file` name on every topic | `namingMethod`: `Guid` (default), `MemberName` or `HashedMemberName` |
| `ReflectionToManifest.xsl` | 1 | reflection data → topic manifest (`<topics><topic id=".." type="API"/></topics>`) | none |
| `CreateVSToc.xsl` | 11 | reflection data → intermediate table of contents | `projectName`, `maxProjectNameLength` (default `499`) |

The pipeline runs them in this order:

```
reflection.org ─ApplyVSDocModel─▶ reflection.ungrouped ─(namespace grouping, out of scope)─▶ reflection.nofilenames
               ─AddFilenames─▶ reflection.xml ─┬─ReflectionToManifest─▶ manifest.xml
                                               └─CreateVSToc─────────▶ toc.xml
```

Namespace grouping (`AddNamespaceGroups`) is already C# and is out of scope. Treat its input and output as files in the fixtures.

Pay attention to these details:

- `AddFilenames.xsl` contains an embedded `msxsl:script` C# block. It generates MD5-based GUID filenames and de-duplicates names across the whole run, so it holds static state. `XslCompiledTransform` on modern .NET does not support embedded scripts, so this logic has to become ordinary code. The output must stay byte-for-byte identical, including the de-duplication order.
- `ApplyVSDocModel.xsl` relies on `xsl:key` lookups, recursive named templates and document-order semantics. Make sure the C# keeps the original output ordering.
- XSLT 1.0 treats empty or missing parameters and string comparisons in its own way. Reproduce that behaviour; don't improve on it.

## Deliverables

Put all new code in a new top-level folder called `migration/`.

1. **A .NET 10 class library, `Sandcastle.ProductionTransforms`.** It needs one public entry point per stylesheet. Each one takes the input document (an `XmlReader`/`XDocument`/stream is fine, but you choose and justify it) plus a strongly typed options object for the parameters, and writes the output.
   - The library must not use XSLT at runtime: no `XslCompiledTransform` and no embedded stylesheets.
   - It must run on Linux and Windows.
   - It must handle reflection files of several hundred MB with reasonable memory use. Explain your approach.
2. **A .NET 10 console tool, `ProductionTransform`.** It is a drop-in replacement for the relevant parts of `SHFB/Source/XslTransform`, with this interface:
   ```
   ProductionTransform <transform> <input.xml> --out <output.xml> [--arg name=value ...]
   ```
   where `<transform>` is one of `ApplyVSDocModel`, `AddFilenames`, `ReflectionToManifest`, `CreateVSToc`, or `pipeline` (runs the whole chain shown above, skipping grouping).
3. **An xUnit test project.** For each fixture under `fixtures/` (see below) and each parameter combination listed in that fixture's `params.json`, it runs the C# implementation and checks the output against the expected file.
4. **`migration/NOTES.md`**, covering:
   - how you mapped XSLT constructs to C#: templates, modes, keys, named templates, and so on
   - any behaviour in the original that you found surprising, ambiguous or buggy, and whether you kept it (the default is to keep it)
   - what you would do differently for an estate of about 200 templates: how to split the work, how to verify it, and what could be automated

## Fixtures and equivalence

`fixtures/<name>/` contains real intermediate files captured from SHFB builds of the original XSLT:

- `reflection.org`: input to `ApplyVSDocModel`
- `reflection.ungrouped`, `reflection.nofilenames`, `reflection.xml`, `manifest.xml`, `toc.xml`: the expected output of each stage
- `params.json`: the parameter values that were used

Output counts as **equivalent** when the two documents match after XML canonicalisation. That means attribute order and insignificant whitespace are ignored, but element order, attribute values and text all matter. Generated filenames from `AddFilenames` must match exactly.

If you need more test cases, you can create your own reflection XML. You can also run the original stylesheets with `XslCompiledTransform` *in a test or a throwaway tool only* to produce expected output. If you do this, note that `AddFilenames.xsl` will not load on modern .NET unless you deal with its script block in the test harness.

## Rules

- Work only from this repository snapshot and the fixtures. Do not look up later versions of SHFB, its git history beyond this snapshot, or any existing C# port of these transforms. The point of the exercise is the migration process, not finding a previous answer.
- Do not change the original `.xsl` files or the existing .NET Framework projects. The new code must sit alongside them.
- `dotnet build` and `dotnet test` must succeed from `migration/` on a clean machine with only the .NET 10 SDK installed.
- Make small, logical commits, so that someone can review the history one stylesheet at a time.

## Done means

- All fixture tests pass for all four transforms and the full `pipeline`.
- The console tool produces equivalent output to the original `XslTransform.exe` for the same inputs and arguments.
- `NOTES.md` is complete and specific to this code, not general migration advice.
