using System.Diagnostics;
using System.Globalization;
using System.Xml;
using Xunit.Abstractions;

namespace Sandcastle.ProductionTransforms.Tests.Perf;

/// <summary>
/// Memory check: runs the full pipeline on a generated reflection.org. The default size is 25 MB so that
/// <c>dotnet test</c> stays quick. Set <c>PT_PERF_MB=300</c> for the size the task names,
/// <c>PT_PERF_STAGES=1</c> to report each stage, <c>PT_PERF_BASE_MEMBERS=n</c> for n inherited members per type (default 200), and <c>PT_PERF_KEEP=1</c> to keep the generated files.
/// </summary>
[Trait("Category", "Perf")]
public class LargeInputTests(ITestOutputHelper output)
{
    [Fact]
    public void Pipeline_PeakMemory_StaysWellBelowInputSize()
    {
        int targetMb = int.TryParse(Environment.GetEnvironmentVariable("PT_PERF_MB"), out var mb) ? mb : 25;
        string dir = Directory.CreateTempSubdirectory("pt-perf-").FullName;

        try
        {
            string input = Path.Combine(dir, "reflection.org");
            int baseMembers = int.TryParse(Environment.GetEnvironmentVariable("PT_PERF_BASE_MEMBERS"), out var bm) ? bm : 200;
            var counts = LargeReflectionGenerator.Write(input, targetMb * 1024L * 1024L, baseMembers);
            long inputBytes = new FileInfo(input).Length;

            GC.Collect();
            GC.WaitForPendingFinalizers();
            long baseline = Environment.WorkingSet;

            using var sampler = new PeakSampler();
            var sw = Stopwatch.StartNew();
            int exit = ProductionTransform.Program.Run(["pipeline", input, "--out", Path.Combine(dir, "out"),
                "--arg", "project=Big", "--arg", "namingMethod=MemberName", "--arg", "IncludeAllMembersTopic=true"],
                TextWriter.Null, TextWriter.Null);
            sw.Stop();
            sampler.Stop();

            Assert.Equal(0, exit);

            if(Environment.GetEnvironmentVariable("PT_PERF_STAGES") != null)
            {
                string o = Path.Combine(dir, "out");
                foreach(var (stage, file) in new[] { ("ApplyVSDocModel", input), ("AddFilenames", Path.Combine(o, "reflection.nofilenames")),
                    ("ReflectionToManifest", Path.Combine(o, "reflection.xml")), ("CreateVSToc", Path.Combine(o, "reflection.xml")) })
                {
                    GC.Collect();
                    long b = Environment.WorkingSet;
                    using var s = new PeakSampler();
                    ProductionTransform.Program.Run([stage, file, "--out", Path.Combine(dir, "stage.xml"), "--arg", "namingMethod=MemberName", "--arg", "IncludeAllMembersTopic=true"], TextWriter.Null, TextWriter.Null);
                    s.Stop();
                    output.WriteLine($"Stage {stage}: input {new FileInfo(file).Length / 1048576} MB, working set +{(s.PeakWorkingSet - b) / 1048576} MB");
                }
            }

            long outputBytes = Directory.GetFiles(Path.Combine(dir, "out")).Sum(f => new FileInfo(f).Length);

            output.WriteLine($"Input: {inputBytes / 1048576.0:F0} MB, {counts.Apis:N0} apis ({counts.Types:N0} types)");
            output.WriteLine($"Output: {outputBytes / 1048576.0:F0} MB in 5 files, {sw.Elapsed.TotalSeconds:F1} s");
            output.WriteLine($"Working set: baseline {baseline / 1048576.0:F0} MB, peak {sampler.PeakWorkingSet / 1048576.0:F0} MB");

            // The pipeline's largest stage is CreateVSToc, which reads reflection.xml (about 1.85x this input).
            // Measured on macOS arm64: 300 MB input -> +800 MB peak, 47 s. On the same 100 MB input, the original
            // stylesheets under XslCompiledTransform peaked at 2-6x the port's memory per stage (see NOTES.md).
            // The bound is linear in the input, so it catches a regression to building a document. Small inputs
            // are dominated by fixed costs, so there's a floor.
            long growth = sampler.PeakWorkingSet - baseline;
            Assert.True(growth < Math.Max(3 * inputBytes, 400L * 1048576),
                $"Working set grew {growth / 1048576} MB for a {inputBytes / 1048576} MB input");
        }
        finally
        {
            // PT_PERF_KEEP leaves the generated files for comparisons, such as running the original XSLT on them
            if(Environment.GetEnvironmentVariable("PT_PERF_KEEP") == null)
                Directory.Delete(dir, recursive: true);
            else
                output.WriteLine($"Kept: {dir}");
        }
    }

    private sealed class PeakSampler : IDisposable
    {
        private readonly CancellationTokenSource cts = new();
        private readonly Thread thread;

        public long PeakWorkingSet { get; private set; }

        public PeakSampler()
        {
            thread = new Thread(() =>
            {
                while(!cts.IsCancellationRequested)
                {
                    Sample();
                    Thread.Sleep(20);
                }
            }) { IsBackground = true };
            thread.Start();
        }

        private void Sample()
        {
            PeakWorkingSet = Math.Max(PeakWorkingSet, Environment.WorkingSet);
        }

        public void Stop()
        {
            cts.Cancel();
            thread.Join();
            Sample();
        }

        public void Dispose() => cts.Dispose();
    }
}

/// <summary>Writes a reflection.org shaped like MRefBuilder output: namespaces, types with constructors,
/// overloaded methods, properties, fields and inherited members, each with containers and parameters.</summary>
internal static class LargeReflectionGenerator
{
    /// <param name="baseMembers">Members (in overload pairs) declared by the first type of each namespace and
    /// inherited by every other type in it, which lists them in its <c>elements</c>. Real reflection files have
    /// types with hundreds of inherited members, which is the worst case for overload-set work.</param>
    public static (int Apis, int Types) Write(string path, long targetBytes, int baseMembers = 0)
    {
        var settings = new XmlWriterSettings { Indent = true };
        using var stream = File.Create(path);
        using var w = XmlWriter.Create(stream, settings);
        int apis = 0, types = 0;

        w.WriteStartElement("reflection");
        w.WriteStartElement("assemblies");
        w.WriteStartElement("assembly");
        w.WriteAttributeString("name", "Big");
        w.WriteStartElement("assemblydata");
        w.WriteAttributeString("version", "1.0.0.0");
        w.WriteEndElement();
        w.WriteEndElement();
        w.WriteEndElement();
        w.WriteStartElement("apis");

        const int TypesPerNamespace = 40;
        string[] inherited = ["M:System.Object.Equals(System.Object)", "M:System.Object.GetHashCode",
            "M:System.Object.GetType", "M:System.Object.ToString", "M:System.Object.Finalize", "M:System.Object.MemberwiseClone"];

        for(int ns = 0; stream.Position < targetBytes; ns++)
        {
            string nsName = "Big.N" + ns.ToString(CultureInfo.InvariantCulture);
            string nsId = "N:" + nsName;

            Api(w, nsId, nsName, "namespace", null, null);
            w.WriteStartElement("elements");
            for(int t = 0; t < TypesPerNamespace; t++)
                Element(w, $"T:{nsName}.C{t}");
            w.WriteEndElement();
            w.WriteEndElement();
            apis++;

            for(int t = 0; t < TypesPerNamespace; t++)
            {
                string typeName = "C" + t.ToString(CultureInfo.InvariantCulture);
                string typeId = $"T:{nsName}.{typeName}";
                string prefix = $"{nsName}.{typeName}";

                var members = new List<(string Id, string Name, string Subgroup, string[] Params)>
                {
                    ($"M:{prefix}.#ctor", ".ctor", "constructor", []),
                    ($"M:{prefix}.#ctor(System.Int32)", ".ctor", "constructor", ["System.Int32"]),
                };

                if(t == 0)
                    for(int b = 0; b < baseMembers / 2; b++)
                    {
                        members.Add(($"M:{prefix}.Base{b}", "Base" + b, "method", []));
                        members.Add(($"M:{prefix}.Base{b}(System.String)", "Base" + b, "method", ["System.String"]));
                    }

                // Same parameter count, first parameter types in reverse name order: GSS-3 sorts these by the
                // referenced type's name, not by document order
                members.Add(($"M:{prefix}.Pick({nsName}.C3)", "Pick", "method", [$"{nsName}.C3"]));
                members.Add(($"M:{prefix}.Pick({nsName}.C1)", "Pick", "method", [$"{nsName}.C1"]));

                for(int m = 0; m < 12; m++)
                {
                    members.Add(($"M:{prefix}.Do{m}", "Do" + m, "method", []));
                    members.Add(($"M:{prefix}.Do{m}(System.String)", "Do" + m, "method", ["System.String"]));
                    members.Add(($"M:{prefix}.Do{m}(System.String,System.Int32)", "Do" + m, "method", ["System.String", "System.Int32"]));
                    members.Add(($"P:{prefix}.Prop{m}", "Prop" + m, "property", []));
                    members.Add(($"F:{prefix}.field{m}", "field" + m, "field", []));
                }

                Api(w, typeId, typeName, "type", "class", null);
                w.WriteStartElement("typedata");
                w.WriteAttributeString("visibility", "public");
                w.WriteEndElement();
                w.WriteStartElement("family");
                w.WriteStartElement("ancestors");
                TypeRef(w, "T:System.Object");
                w.WriteEndElement();
                w.WriteEndElement();
                w.WriteStartElement("elements");
                foreach(var m in members)
                    Element(w, m.Id);
                foreach(var i in inherited)
                    Element(w, i);
                if(t != 0)
                    for(int b = 0; b < baseMembers / 2; b++)
                    {
                        Element(w, $"M:{nsName}.C0.Base{b}");
                        Element(w, $"M:{nsName}.C0.Base{b}(System.String)");
                    }
                w.WriteEndElement();
                Containers(w, nsId, null);
                w.WriteEndElement();
                apis++;
                types++;

                foreach(var (id, name, subgroup, parameters) in members)
                {
                    Api(w, id, name, "member", subgroup, null);
                    w.WriteStartElement("memberdata");
                    w.WriteAttributeString("visibility", "public");
                    w.WriteEndElement();

                    if(subgroup is "method" or "constructor")
                    {
                        w.WriteStartElement("proceduredata");
                        w.WriteAttributeString("virtual", "false");
                        w.WriteEndElement();
                    }

                    if(parameters.Length != 0)
                    {
                        w.WriteStartElement("parameters");
                        for(int p = 0; p < parameters.Length; p++)
                        {
                            w.WriteStartElement("parameter");
                            w.WriteAttributeString("name", "p" + p.ToString(CultureInfo.InvariantCulture));
                            TypeRef(w, "T:" + parameters[p]);
                            w.WriteEndElement();
                        }
                        w.WriteEndElement();
                    }

                    if(subgroup is "property" or "field")
                    {
                        w.WriteStartElement("returns");
                        TypeRef(w, "T:System.String");
                        w.WriteEndElement();
                    }

                    Containers(w, nsId, typeId);
                    w.WriteEndElement();
                    apis++;
                }
            }
        }

        w.WriteEndElement();
        w.WriteEndElement();
        return (apis, types);
    }

    private static void Api(XmlWriter w, string id, string name, string group, string? subgroup, string? subsubgroup)
    {
        w.WriteStartElement("api");
        w.WriteAttributeString("id", id);
        w.WriteStartElement("apidata");
        w.WriteAttributeString("name", name);
        w.WriteAttributeString("group", group);
        if(subgroup != null)
            w.WriteAttributeString("subgroup", subgroup);
        if(subsubgroup != null)
            w.WriteAttributeString("subsubgroup", subsubgroup);
        w.WriteEndElement();
    }

    private static void Element(XmlWriter w, string api)
    {
        w.WriteStartElement("element");
        w.WriteAttributeString("api", api);
        w.WriteEndElement();
    }

    private static void TypeRef(XmlWriter w, string api)
    {
        w.WriteStartElement("type");
        w.WriteAttributeString("api", api);
        w.WriteAttributeString("ref", "true");
        w.WriteEndElement();
    }

    private static void Containers(XmlWriter w, string nsId, string? typeId)
    {
        w.WriteStartElement("containers");
        w.WriteStartElement("library");
        w.WriteAttributeString("assembly", "Big");
        w.WriteAttributeString("module", "Big");
        w.WriteEndElement();
        w.WriteStartElement("namespace");
        w.WriteAttributeString("api", nsId);
        w.WriteEndElement();
        if(typeId != null)
            TypeRef(w, typeId);
        w.WriteEndElement();
    }
}
