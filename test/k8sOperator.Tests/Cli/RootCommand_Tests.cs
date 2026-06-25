using k8s.Operator.Cli;
using k8s.Operator.Cli.Commands;

namespace k8sOperator.Tests.Cli;

public class RootCommand_Tests
{
    [Test]
    public async Task Should_execute_registered_command_and_bind_arguments()
    {
        var services = new ServiceCollection();
        services.AddSingleton<TestCommandState>();

        var serviceProvider = services.BuildServiceProvider();
        var registry = new CommandRegistry(serviceProvider)
            .Add<TestCommand>();
        var sut = new RootCommand(registry);

        using var consoleOutput = new StringWriter();
        var exitCode = await sut.ExecuteAsync(["test", "--name", "demo", "input-value"], consoleOutput);
        var state = serviceProvider.GetRequiredService<TestCommandState>();

        await Assert.That(exitCode).IsEqualTo(42);
        await Assert.That(state.Name).IsEqualTo("demo");
        await Assert.That(state.Input).IsEqualTo("input-value");
        await Assert.That(state.Args).IsEquivalentTo(["--name", "demo", "input-value"]);
    }

    [Test]
    public async Task Should_return_error_for_unknown_command()
    {
        var serviceProvider = new ServiceCollection().BuildServiceProvider();
        var registry = new CommandRegistry(serviceProvider);
        var sut = new RootCommand(registry);
        using var consoleOutput = new StringWriter();

        var exitCode = await sut.ExecuteAsync(["missing"], consoleOutput);

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(consoleOutput.ToString()).Contains("Unknown command: missing");

    }

    public sealed class TestCommandState
    {
        public string? Name { get; set; }

        public string? Input { get; set; }

        public string[] Args { get; set; } = [];
    }

    [OperatorCommand("test", "Test command", 0)]
    public sealed class TestCommand(TestCommandState state) : IOperatorCommand
    {
        [Option(Name = "--name")]
        public string? Name { get; set; }

        [Argument(Name = "input", Position = 0)]
        public string? Input { get; set; }

        public Task<int> ExecuteAsync(string[] args, TextWriter writer)
        {
            state.Name = Name;
            state.Input = Input;
            state.Args = args;

            return Task.FromResult(42);
        }
    }
}
