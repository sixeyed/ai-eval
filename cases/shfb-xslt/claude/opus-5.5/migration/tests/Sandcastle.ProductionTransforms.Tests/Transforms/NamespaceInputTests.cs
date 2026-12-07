using Sandcastle.ProductionTransforms.Tests.Harness;

namespace Sandcastle.ProductionTransforms.Tests.Transforms;

/// <summary>
/// The stages that copy source nodes (ApplyVSDocModel, AddFilenames) refuse namespace declarations, because
/// xsl:copy-of copies in-scope namespace nodes and the port doesn't reproduce that. The stages that only
/// build new elements accept them. They must, because AddFilenames' own output declares msxsl and ddue (AF-14).
/// </summary>
public class NamespaceInputTests
{
    private const string Api = "<api id='T:X.C'><apidata name='C' group='type' subgroup='class'/><elements><element api='M:X.C.F'/></elements></api>";

    public static TheoryData<string> Declarations => new()
    {
        $"<reflection xmlns:x='urn:x'><apis>{Api}</apis></reflection>",                 // on the root
        $"<reflection><apis xmlns:x='urn:x'>{Api}</apis></reflection>",                 // on apis
        "<reflection><apis><api id='T:X.C'><z:elements xmlns:z='urn:z'/></api></apis></reflection>",   // inside an api
        "<reflection><assemblies><assembly name='A' xmlns:q='urn:q'/></assemblies><apis/></reflection>",   // inside assemblies
    };

    [Theory]
    [MemberData(nameof(Declarations))]
    public void CopyingStages_RejectNamespaceDeclarations(string xml)
    {
        Assert.Throws<InvalidDataException>(() => ProductionTransforms.Transforms.ApplyVSDocModel(
            ReflectionSource.FromString(xml), Stream.Null, new ApplyVSDocModelOptions()));
        Assert.Throws<InvalidDataException>(() => ProductionTransforms.Transforms.AddFilenames(
            ReflectionSource.FromString(xml), Stream.Null, new AddFilenamesOptions { NamingMethod = NamingMethod.MemberName }));
    }

    [Theory]
    [MemberData(nameof(Declarations))]
    public void BuildingStages_AcceptNamespaceDeclarations(string xml)
    {
        ProductionTransforms.Transforms.ReflectionToManifest(ReflectionSource.FromString(xml), Stream.Null);
        ProductionTransforms.Transforms.CreateVSToc(ReflectionSource.FromString(xml), Stream.Null, new CreateVSTocOptions());
    }

    [Fact]
    public void XmlPrefixedAttributes_AreNotDeclarations()
    {
        var xml = "<reflection><apis><api id='N:A' xml:lang='en'><apidata name='A' group='namespace'/></api></apis></reflection>";
        var output = Run.ToString(o => ProductionTransforms.Transforms.ApplyVSDocModel(ReflectionSource.FromString(xml), o, new ApplyVSDocModelOptions()));
        Assert.Contains("xml:lang=\"en\"", output);
    }
}
