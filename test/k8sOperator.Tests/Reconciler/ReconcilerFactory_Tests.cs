using k8s;
using k8s.Models;
using k8s.Operator;
using k8s.Operator.Reconciler;
using k8sOperator.Tests.TestKube;

namespace k8sOperator.Tests.Reconciler;

public class ReconcilerFactory_Tests
{
    [Test]
    public async Task Should_return_same_reconciler_on_repeated_create_call()
    {
        using var server = new TestKubeApiServer();

        var services = new ServiceCollection();

        services.AddOperator(x =>
        {
            x.Kubernetes = server.GetKubernetesClientConfiguration();
            x.Namespace = "default";
        });

        var serviceProvider = services.BuildServiceProvider();
        var factory = serviceProvider.GetRequiredService<ReconcilerFactory>();

        Task<IReconcileResult> Handler(ReconcileContext context)
            => Task.FromResult(ReconcileResult.Success<TestResource>(x => { }));

        var reconciler = factory.Create<TestResource>(Handler);

        await Assert.That(reconciler).IsNotNull();
    }

    [Test]
    public async Task Should_throw_when_registering_duplicate_reconciler_for_same_type()
    {
        using var server = new TestKubeApiServer();

        var services = new ServiceCollection();

        services.AddOperator(x =>
        {
            x.Kubernetes = server.GetKubernetesClientConfiguration();
            x.Namespace = "default";
        });

        var serviceProvider = services.BuildServiceProvider();
        var factory = serviceProvider.GetRequiredService<ReconcilerFactory>();

        Task<IReconcileResult> Handler(ReconcileContext context)
            => Task.FromResult(ReconcileResult.Success<TestResource>(x => { }));

        factory.Create<TestResource>(Handler);

        var exception = await Assert.That(() => factory.Create<TestResource>(Handler))
            .Throws<InvalidOperationException>();

        await Assert.That(exception.Message)
            .IsEqualTo(Errors.DuplicateReconcilerRegistration(typeof(TestResource).FullName!).Message);
    }

    [KubernetesEntity(Group = "tests.k8s.io", ApiVersion = "v1", Kind = "TestResource", PluralName = "testresources")]
    private sealed class TestResource : IKubernetesObject<V1ObjectMeta>
    {
        public string ApiVersion { get; set; } = "tests.k8s.io/v1";
        public string Kind { get; set; } = "TestResource";
        public V1ObjectMeta Metadata { get; set; } = new();
    }
}
