using k8s.Operator.Cli.Commands;
using k8s.Operator.Configuration;
using Microsoft.Extensions.Options;

namespace k8sOperator.Tests.Cli;

public class VersionCommand_Tests
{
    [Test]
    public async Task Should_render_name_version_and_image()
    {
        var command = new VersionCommand(
            Options.Create(new OperatorOptions
            {
                Name = "demo-operator",
                Version = "1.2.3",
                Namespace = "default",
                Container = new OperatorOptions.ContainerConfiguration
                {
                    Image = "demo-image",
                    Tag = "9.9.9"
                }
            }));

        using var writer = new StringWriter();
        var exitCode = await command.ExecuteAsync([], writer);
        var output = writer.ToString();

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(output).Contains("demo-operator v1.2.3");
        await Assert.That(output).Contains("demo-image:9.9.9");
    }
}
