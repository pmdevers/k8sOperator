using k8s.Operator.Configuration;
using k8s.Operator.Hosting;
using k8s.Operator.Informer;
using k8s.Operator.Reconciler;
using k8sOperator.Tests.TestKube;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace k8sOperator.Tests.Hosting;

public class OperatorHostedService_Tests
{
    [Test]
    public async Task Should_start_and_stop_without_errors_when_start_token_is_canceled()
    {
        using var server = new TestKubeApiServer();

        var sut = CreateHostedService(server);
        using var startCts = new CancellationTokenSource();
        startCts.Cancel();

        await Assert.That(() => sut.StartAsync(startCts.Token)).ThrowsNothing();
        await Assert.That(() => sut.StopAsync(CancellationToken.None)).ThrowsNothing();
    }

    [Test]
    public async Task Should_stop_without_errors_when_not_started()
    {
        using var server = new TestKubeApiServer();

        var sut = CreateHostedService(server);

        await Assert.That(() => sut.StopAsync(CancellationToken.None)).ThrowsNothing();
    }

    private static OperatorHostedService CreateHostedService(TestKubeApiServer server)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        var serviceProvider = services.BuildServiceProvider();
        var informerFactory = new SharedInformerFactory(server.Client, JsonSerializerOptions.Web, serviceProvider);
        var reconcilerFactory = new ReconcilerFactory(informerFactory, serviceProvider);
        var logger = serviceProvider.GetRequiredService<ILogger<OperatorHostedService>>();

        var options = Options.Create(new OperatorOptions
        {
            Name = "demo-operator",
            Version = "1.0.0",
            Namespace = "default"
        });

        return new OperatorHostedService(server.Client, logger, informerFactory, reconcilerFactory, options);
    }
}
