using k8s;
using k8s.Models;
using k8s.Operator.Cli.Commands;
using k8s.Operator.Configuration;

namespace k8sOperator.Tests.Cli;

public class CreateCommand_Tests
{
    [Test]
    public async Task Should_render_yaml_for_known_resource()
    {
        var options = new OperatorOptions
        {
            Name = "demo-operator",
            Version = "1.0.0",
            Namespace = "default",
            Container = new OperatorOptions.ContainerConfiguration
            {
                Image = "demo-image"
            }
        };
        options.Install.Resources.Add(typeof(TestResource));

        var command = new CreateCommand(options);

        using var writer = new StringWriter();
        var exitCode = await command.ExecuteAsync(["TestResource"], writer);
        var output = writer.ToString();

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(output).Contains("kind: TestResource");
        await Assert.That(output).Contains("namespace: default");
    }

    [KubernetesEntity(Group = "tests.k8s.io", ApiVersion = "v1", Kind = "TestResource", PluralName = "testresources")]
    private sealed class TestResource : IKubernetesObject<V1ObjectMeta>
    {
        public string ApiVersion { get; set; } = "tests.k8s.io/v1";
        public string Kind { get; set; } = "TestResource";
        public V1ObjectMeta Metadata { get; set; } = new();
    }
}
