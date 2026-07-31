using k8s.Operator.Cli.Commands;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace k8sOperator.Tests.Cli;

public class OperatorCommand_Tests
{
    [Test]
    public async Task Should_run_host_and_return_zero()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddHostedService<StopImmediatelyHostedService>();

        using var host = builder.Build();
        var command = new OperatorCommand(host);

        using var writer = new StringWriter();
        var exitCode = await command.ExecuteAsync([], writer);

        await Assert.That(exitCode).IsEqualTo(0);
    }

    private sealed class StopImmediatelyHostedService(IHostApplicationLifetime lifetime) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            lifetime.StopApplication();
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
