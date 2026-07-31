using k8s;
using k8s.Models;
using k8s.Operator;
using k8s.Operator.Informer;
using k8sOperator.Tests.TestKube;

namespace k8sOperator.Tests.Informer;

public class Informer_Tests
{
    [Test]
    public async Task Should_create_single_informer_per_resource_type()
    {
        using var server = new TestKubeApiServer();

        var services = new ServiceCollection();
        services.AddOperator(x =>
        {
            x.Kubernetes = server.GetKubernetesClientConfiguration();
            x.Namespace = "default";
        });

        var serviceProvider = services.BuildServiceProvider();
        var factory = serviceProvider.GetRequiredService<SharedInformerFactory>();

        var first = factory.GetInformer<TestResource>("default");
        var second = factory.GetInformer<TestResource>("other");

        await Assert.That(first).IsSameReferenceAs(second);
    }

    [Test]
    public async Task Should_list_items_added_to_indexer()
    {
        using var server = new TestKubeApiServer();

        var services = new ServiceCollection();
        services.AddOperator(x =>
        {
            x.Kubernetes = server.GetKubernetesClientConfiguration();
            x.Namespace = "default";
        });

        var serviceProvider = services.BuildServiceProvider();
        var informer = serviceProvider.GetRequiredService<IInformer<TestResource>>();

        var resource = new TestResource
        {
            Metadata = new V1ObjectMeta
            {
                Name = "demo",
                NamespaceProperty = "default"
            }
        };

        informer.Indexer.AddOrUpdate(resource);
        var listed = informer.List().ToArray();

        await Assert.That(listed.Length).IsEqualTo(1);
        await Assert.That(listed[0]).IsSameReferenceAs(resource);
    }

    [KubernetesEntity(Group = "tests.k8s.io", ApiVersion = "v1", Kind = "TestResource", PluralName = "testresources")]
    private sealed class TestResource : IKubernetesObject<V1ObjectMeta>
    {
        public string ApiVersion { get; set; } = "tests.k8s.io/v1";
        public string Kind { get; set; } = "TestResource";
        public V1ObjectMeta Metadata { get; set; } = new();
    }
}
