using k8s;
using k8s.Models;
using k8s.Operator;
using k8s.Operator.Informer;
using k8s.Operator.Reconciler;
using k8sOperator.Tests.TestKube;

namespace k8sOperator.Tests.Reconciler;

public class ReconcileContext_Tests
{
    [Test]
    public async Task Should_expose_public_api_members()
    {
        using var server = new TestKubeApiServer();

        var services = new ServiceCollection();
        services.AddOperator(x =>
        {
            x.Kubernetes = server.GetKubernetesClientConfiguration();
            x.Namespace = "default";
        });

        var serviceProvider = services.BuildServiceProvider();
        var resource = new TestResource
        {
            Metadata = new V1ObjectMeta
            {
                Name = "demo",
                NamespaceProperty = "default"
            }
        };

        var context = new ReconcileContext<TestResource>(
            serviceProvider,
            new TestInformer<TestResource>(),
            new TestQueue<TestResource>(),
            resource,
            CancellationToken.None);

        await Assert.That(context.ServiceProvider).IsSameReferenceAs(serviceProvider);
        await Assert.That(context.Resource).IsSameReferenceAs(resource);
        await Assert.That(context.GetResource<TestResource>()).IsSameReferenceAs(resource);
        await Assert.That(context.Logger).IsNotNull();
        await Assert.That(context.TypedLogger).IsTypeOf<ILogger<TestResource>>();
        await Assert.That(context.Kubernetes).IsNotNull();
        await Assert.That(context.Configuration.Namespace).IsEqualTo("default");
        await Assert.That(context.CancellationToken).IsEqualTo(CancellationToken.None);
    }

    [Test]
    public async Task Should_resolve_informer_for_requested_resource_type()
    {
        using var server = new TestKubeApiServer();

        var services = new ServiceCollection();

        services.AddOperator(x =>
        {
            x.Kubernetes = server.GetKubernetesClientConfiguration();
            x.Namespace = "default";
        });

        var serviceProvider = services.BuildServiceProvider();
        var context = new ReconcileContext<TestResource>(
            serviceProvider,
            new TestInformer<TestResource>(),
            new TestQueue<TestResource>(),
            new TestResource
            {
                Metadata = new V1ObjectMeta
                {
                    Name = "demo",
                    NamespaceProperty = "default"
                }
            },
            CancellationToken.None);

        var informer = context.GetInformer<TestResource>();

        await Assert.That(informer).IsNotNull();
        await Assert.That(informer.Indexer).IsNotNull();
    }

    [Test]
    public async Task Should_throw_for_invalid_resource_cast()
    {
        using var server = new TestKubeApiServer();

        var services = new ServiceCollection();

        services.AddOperator(x =>
        {
            x.Kubernetes = server.GetKubernetesClientConfiguration();
            x.Namespace = "default";
        });

        var serviceProvider = services.BuildServiceProvider();
        var context = new ReconcileContext<TestResource>(
            serviceProvider,
            new TestInformer<TestResource>(),
            new TestQueue<TestResource>(),
            new TestResource
            {
                Metadata = new V1ObjectMeta
                {
                    Name = "demo",
                    NamespaceProperty = "default"
                }
            },
            CancellationToken.None);

        var exception = await Assert.That(() => context.GetResource<string>()).Throws<InvalidCastException>();

        await Assert.That(exception.Message)
            .IsEqualTo(Errors.CannotCastResource(typeof(TestResource).Name, typeof(string).Name).Message);
    }

    [KubernetesEntity(Group = "tests.k8s.io", ApiVersion = "v1", Kind = "TestResource", PluralName = "testresources")]
    private sealed class TestResource : IKubernetesObject<V1ObjectMeta>
    {
        public string ApiVersion { get; set; } = "tests.k8s.io/v1";
        public string Kind { get; set; } = "TestResource";
        public V1ObjectMeta Metadata { get; set; } = new();
    }

    private sealed class TestInformer<T> : IInformer<T>
    {
        public event Action<T, CancellationToken>? OnAdd;
        public event Action<T?, T, CancellationToken>? OnUpdate;
        public event Action<T, CancellationToken>? OnDelete;

        public IIndexer<T> Indexer { get; } = new TestIndexer<T>();

        public IEnumerable<T> List() => [];
    }

    private sealed class TestIndexer<T> : IIndexer<T>
    {
        public void AddOrUpdate(T item) { }
        public void Delete(T item) { }
        public T? Get(T item) => default;
        public T? Get(string name, string? ns = null) => default;
        public IEnumerable<T> List() => [];
        public void Replace(IEnumerable<T> items) { }
    }

    private sealed class TestQueue<T> : IWorkQueue<T>
    {
        public ValueTask<T> DequeueAsync(CancellationToken cancellationToken) => ValueTask.FromCanceled<T>(cancellationToken);
        public ValueTask EnqueueAsync(T item, CancellationToken cancellationToken) => ValueTask.CompletedTask;
        public ValueTask Requeue(T item, TimeSpan? delay = null, CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
    }
}
