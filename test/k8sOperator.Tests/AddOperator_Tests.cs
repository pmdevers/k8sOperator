using k8s;
using k8s.Models;
using k8s.Operator;
using k8s.Operator.Cli;
using k8s.Operator.Configuration;
using k8s.Operator.Informer;
using k8s.Operator.Reconciler;
using k8sOperator.Tests.TestKube;
using Microsoft.Extensions.Options;

namespace k8sOperator.Tests;

public class AddOperator_Tests
{
    [Test]
    public async Task Should_register_correct_services()
    {
        using var server = new TestKubeApiServer();

        var services = new ServiceCollection();

        services.AddOperator(x =>
        {
            x.Kubernetes = server.GetKubernetesClientConfiguration();
        });

        var serviceProvider = services.BuildServiceProvider();

        await Assert.That(() => serviceProvider.GetRequiredService<IOptions<OperatorOptions>>()).ThrowsNothing();
        await Assert.That(() => serviceProvider.GetRequiredService<OperatorOptions>()).ThrowsNothing();
        await Assert.That(() => serviceProvider.GetRequiredService<SharedInformerFactory>()).ThrowsNothing();
        await Assert.That(() => serviceProvider.GetRequiredService<ReconcilerFactory>()).ThrowsNothing();
        await Assert.That(() => serviceProvider.GetRequiredService<CommandRegistry>()).ThrowsNothing();
        await Assert.That(() => serviceProvider.GetRequiredService<IWorkQueue<TestResource>>()).ThrowsNothing();
    }

    [Test]
    public async Task Should_Register_Commands()
    {
        using var server = new TestKubeApiServer();
        var services = new ServiceCollection();

        services.AddOperator(x =>
        {
            x.Kubernetes = server.GetKubernetesClientConfiguration();
        });

        var serviceProvider = services.BuildServiceProvider();
        var registry = serviceProvider.GetRequiredService<CommandRegistry>();

        await Assert.That(() => registry.All().Count()).IsEqualTo(6);
    }
}

public class TestResource : IKubernetesObject<V1ObjectMeta>
{
    public string ApiVersion { get; set; } = "v1";
    public string Kind { get; set; } = "TestResource";
    public V1ObjectMeta Metadata { get; set; } = new V1ObjectMeta();
}
