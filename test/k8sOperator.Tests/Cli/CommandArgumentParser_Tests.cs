using k8s.Operator;
using k8s.Operator.Cli;
using k8s.Operator.Cli.Commands;
using k8s.Operator.Cli.Helpers;

namespace k8sOperator.Tests.Cli;

public class CommandArgumentParser_Tests
{
    [Test]
    public async Task Should_throw_when_required_option_is_missing()
    {
        var command = new CommandWithRequiredOption();

        var exception = await Assert.That(() => CommandArgumentParser.Parse(command, []))
            .Throws<InvalidOperationException>();

        await Assert.That(exception.Message).IsEqualTo(Errors.RequiredOptionMissing("--name").Message);
    }

    [Test]
    public async Task Should_throw_when_required_argument_is_missing()
    {
        var command = new CommandWithRequiredArgument();

        var exception = await Assert.That(() => CommandArgumentParser.Parse(command, []))
            .Throws<InvalidOperationException>();

        await Assert.That(exception.Message).IsEqualTo(Errors.RequiredArgumentMissing("target").Message);
    }

    [OperatorCommand("test-options", "Command with a required option", 0)]
    private sealed class CommandWithRequiredOption : IOperatorCommand
    {
        [Option(Name = "--name", Required = true, Description = "A required option")]
        public string? Name { get; set; }

        public Task<int> ExecuteAsync(string[] args, TextWriter writer) => Task.FromResult(0);
    }

    [OperatorCommand("test-args", "Command with a required argument", 0)]
    private sealed class CommandWithRequiredArgument : IOperatorCommand
    {
        [Argument(Name = "target", Required = true, Position = 0, Description = "A required argument")]
        public string? Target { get; set; }

        public Task<int> ExecuteAsync(string[] args, TextWriter writer) => Task.FromResult(0);
    }
}
