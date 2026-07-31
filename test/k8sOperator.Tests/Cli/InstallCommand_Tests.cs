using k8s.Operator.Cli.Commands;
using k8s.Operator.Configuration;
using Microsoft.Extensions.Options;

namespace k8sOperator.Tests.Cli;

public class InstallCommand_Tests
{
    [Test]
    public async Task Should_render_core_manifests()
    {
        var command = new InstallCommand(
            Options.Create(new OperatorOptions
            {
                Name = "demo-operator",
                Version = "1.0.0",
                Namespace = "default",
                Container = new OperatorOptions.ContainerConfiguration
                {
                    Image = "demo-image"
                }
            }))
        {
            SkipCrds = true,
            SkipDeployment = true,
            NamespaceOverride = "operators"
        };

        using var writer = new StringWriter();
        var exitCode = await command.ExecuteAsync([], writer);
        var output = writer.ToString();

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(output).Contains("kind: ClusterRole");
        await Assert.That(output).Contains("kind: ClusterRoleBinding");
        await Assert.That(output).Contains("kind: Namespace");
    }
}
