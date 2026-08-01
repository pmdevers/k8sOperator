using k8s.Operator;
using k8s.Operator.Cli;

namespace k8sOperator.Tests.Cli;

public class CommandRegistry_Tests
{
    [Test]
    public async Task Should_throw_when_adding_command_type_without_OperatorCommandAttribute()
    {
        var serviceProvider = new ServiceCollection().BuildServiceProvider();
        var registry = new CommandRegistry(serviceProvider);

        var exception = await Assert.That(() => registry.Add<CommandWithoutAttribute>())
            .Throws<ArgumentException>();

        await Assert.That(exception.Message).StartsWith(Errors.MissingOperatorCommandAttribute().Message);
    }

    private sealed class CommandWithoutAttribute : IOperatorCommand
    {
        public Task<int> ExecuteAsync(string[] args, TextWriter writer) => Task.FromResult(0);
    }
}
