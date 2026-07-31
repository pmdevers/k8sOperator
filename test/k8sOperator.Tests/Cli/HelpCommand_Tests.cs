using k8s.Operator.Cli;
using k8s.Operator.Cli.Commands;
using k8s.Operator.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace k8sOperator.Tests.Cli;

public class HelpCommand_Tests
{
    [Test]
    public async Task Should_render_command_help_for_registered_command()
    {
        var services = new ServiceCollection();
        var serviceProvider = services.BuildServiceProvider();
        var registry = new CommandRegistry(serviceProvider)
            .Add<TestCliCommand>();

        var command = new HelpCommand(
            Options.Create(new OperatorOptions
            {
                Name = "demo-operator",
                Namespace = "default"
            }),
            registry)
        {
            CommandName = "test-cli"
        };

        using var writer = new StringWriter();
        var exitCode = await command.ExecuteAsync([], writer);
        var output = writer.ToString();

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(output).Contains("USAGE:");
        await Assert.That(output).Contains("test-cli");
    }

    [OperatorCommand("test-cli", "Test command for help output", 10)]
    private sealed class TestCliCommand : IOperatorCommand
    {
        public Task<int> ExecuteAsync(string[] args, TextWriter writer) => Task.FromResult(0);
    }
}
