using k8s.Operator;
using k8s.Operator.Configuration;
using Microsoft.Extensions.Configuration;
using System.Reflection;
using System.Reflection.Emit;

namespace k8sOperator.Tests.Configuration;

public class OperatorConfigurationProvider_Tests
{
    [Test]
    public async Task Should_return_default_values_when_no_configuration_is_provided()
    {
        var sut = new OperatorConfigurationProvider(configuration: null, assembly: typeof(OperatorConfigurationProvider_Tests).Assembly);

        var result = sut.Build();

        await Assert.That(result.Name).IsEqualTo("my-operator");
        await Assert.That(result.Version).IsEqualTo("0.0.1");
        await Assert.That(result.Namespace).IsNull();
    }

    [Test]
    public async Task Should_apply_values_from_configuration()
    {
        var settings = new Dictionary<string, string?>
        {
            ["Operator:Name"] = "configured-operator",
            ["Operator:Version"] = "2.0.0",
            ["Operator:Namespace"] = "operators",
            ["Operator:Container:Registry"] = "ghcr.io",
            ["Operator:Container:Organization"] = "acme",
            ["Operator:Container:Image"] = "sample",
            ["Operator:Container:Tag"] = "v2",
            ["Operator:Container:Digest"] = "sha256:abc"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        var sut = new OperatorConfigurationProvider(configuration, typeof(OperatorConfigurationProvider_Tests).Assembly);

        var result = sut.Build();

        await Assert.That(result.Name).IsEqualTo("configured-operator");
        await Assert.That(result.Version).IsEqualTo("2.0.0");
        await Assert.That(result.Namespace).IsEqualTo("operators");
        await Assert.That(result.Container.Registry).IsEqualTo("ghcr.io");
        await Assert.That(result.Container.Organization).IsEqualTo("acme");
        await Assert.That(result.Container.Image).IsEqualTo("sample");
        await Assert.That(result.Container.Tag).IsEqualTo("v2");
        await Assert.That(result.Container.Digest).IsEqualTo("sha256:abc");
    }

    [Test]
    public async Task Should_apply_values_from_assembly_attributes()
    {
        var assembly = CreateAssemblyWithOperatorAttributes(
            name: "attr-operator",
            version: "1.4.5",
            ns: "attr-ns",
            registry: "docker.io",
            organization: "org",
            image: "img",
            tag: "latest",
            digest: null);

        var sut = new OperatorConfigurationProvider(configuration: null, assembly: assembly);

        var result = sut.Build();

        await Assert.That(result.Name).IsEqualTo("attr-operator");
        await Assert.That(result.Version).IsEqualTo("1.4.5");
        await Assert.That(result.Namespace).IsEqualTo("attr-ns");
        await Assert.That(result.Container.Registry).IsEqualTo("docker.io");
        await Assert.That(result.Container.Organization).IsEqualTo("org");
        await Assert.That(result.Container.Image).IsEqualTo("img");
        await Assert.That(result.Container.Tag).IsEqualTo("latest");
    }

    [Test]
    public async Task Should_prioritize_configuration_over_assembly_attributes()
    {
        var assembly = CreateAssemblyWithOperatorAttributes(
            name: "attr-operator",
            version: "1.0.0",
            ns: "attr-ns",
            registry: "docker.io",
            organization: "attr-org",
            image: "attr-image",
            tag: "attr-tag",
            digest: null);

        var settings = new Dictionary<string, string?>
        {
            ["Operator:Name"] = "config-operator",
            ["Operator:Version"] = "9.9.9",
            ["Operator:Namespace"] = "config-ns",
            ["Operator:Container:Image"] = "config-image",
            ["Operator:Container:Tag"] = "config-tag"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        var sut = new OperatorConfigurationProvider(configuration, assembly);

        var result = sut.Build();

        await Assert.That(result.Name).IsEqualTo("config-operator");
        await Assert.That(result.Version).IsEqualTo("9.9.9");
        await Assert.That(result.Namespace).IsEqualTo("config-ns");
        await Assert.That(result.Container.Image).IsEqualTo("config-image");
        await Assert.That(result.Container.Tag).IsEqualTo("config-tag");
        await Assert.That(result.Container.Organization).IsEqualTo("attr-org");
    }

    private static Assembly CreateAssemblyWithOperatorAttributes(
        string name,
        string version,
        string ns,
        string? registry,
        string? organization,
        string image,
        string? tag,
        string? digest)
    {
        var assemblyName = new AssemblyName($"TestAssembly_{Guid.NewGuid():N}");
        var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(assemblyName, AssemblyBuilderAccess.Run);
        _ = assemblyBuilder.DefineDynamicModule("Main");

        var nameCtor = typeof(OperatorNameAttribute).GetConstructor([typeof(string)])!;
        var versionCtor = typeof(OperatorVersionAttribute).GetConstructor([typeof(string)])!;
        var namespaceCtor = typeof(OperatorNamespaceAttribute).GetConstructor([typeof(string)])!;
        var containerCtor = typeof(ContainerAttribute).GetConstructor([
            typeof(string),
            typeof(string),
            typeof(string),
            typeof(string),
            typeof(string)
        ])!;

        assemblyBuilder.SetCustomAttribute(new CustomAttributeBuilder(nameCtor, [name]));
        assemblyBuilder.SetCustomAttribute(new CustomAttributeBuilder(versionCtor, [version]));
        assemblyBuilder.SetCustomAttribute(new CustomAttributeBuilder(namespaceCtor, [ns]));
        assemblyBuilder.SetCustomAttribute(new CustomAttributeBuilder(containerCtor, [registry, organization, image, tag, digest]));

        return assemblyBuilder;
    }

    [Test]
    public async Task Should_throw_when_operator_name_is_not_valid_kubernetes_name()
    {
        var options = new OperatorOptions { Name = "INVALID_NAME", Namespace = "default" };

        var exception = await Assert.That(() => options.Validate()).Throws<ArgumentException>();

        await Assert.That(exception.Message).StartsWith(Errors.InvalidKubernetesName("Operator name", nameof(OperatorOptions.Name)).Message);
    }

    [Test]
    public async Task Should_throw_when_namespace_is_not_valid_kubernetes_name()
    {
        var options = new OperatorOptions { Name = "my-operator", Namespace = "INVALID_NS" };

        var exception = await Assert.That(() => options.Validate()).Throws<ArgumentException>();

        await Assert.That(exception.Message).StartsWith(Errors.InvalidKubernetesName("Namespace", nameof(OperatorOptions.Namespace)).Message);
    }
}
