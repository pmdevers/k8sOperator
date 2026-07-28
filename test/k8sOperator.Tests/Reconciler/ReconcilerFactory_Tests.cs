using k8s;
using k8s.Models;
using k8s.Operator;
using k8s.Operator.Reconciler;
using k8sOperator.Tests.TestKube;

namespace k8sOperator.Tests.Reconciler;

public class ReconcilerFactory_Tests
{
    [Test]
    public async Task Should_create_single_reconciler_per_resource_type_with_non_generic_delegate()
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

        var first = factory.Create<TestResource>(Handler);
        var second = factory.Create<TestResource>(Handler);

        await Assert.That(first).IsSameReferenceAs(second);
    }

    [KubernetesEntity(Group = "tests.k8s.io", ApiVersion = "v1", Kind = "TestResource", PluralName = "testresources")]
    private sealed class TestResource : IKubernetesObject<V1ObjectMeta>
    {
        public string ApiVersion { get; set; } = "tests.k8s.io/v1";
        public string Kind { get; set; } = "TestResource";
        public V1ObjectMeta Metadata { get; set; } = new();
    }
}
