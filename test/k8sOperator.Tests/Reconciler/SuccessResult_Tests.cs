using k8s;
using k8s.Models;
using k8s.Operator;
using k8s.Operator.Informer;
using k8s.Operator.Reconciler;
using k8sOperator.Tests.TestKube;

namespace k8sOperator.Tests.Reconciler;

public class SuccessResult_Tests
{
    [Test]
    public async Task Should_execute_status_patch_for_typed_context()
    {
        TestResource? patchedStatus = null;

        using var server = new TestKubeApiServer(api =>
        {
            api.CustomObjects.GetNamespacedCustomObjectAsync<TestResource>(resource: x =>
            {
                x.Metadata = new V1ObjectMeta
                {
                    Name = "demo",
                    NamespaceProperty = "default"
                };
                x.Status = new TestStatus();
            });
            api.CustomObjects.PatchNamespacedCustomObjectStatusAsync<TestResource>();
        });

        var serviceProvider = CreateServiceProvider(server);
        var resource = new TestResource
        {
            Metadata = new V1ObjectMeta
            {
                Name = "demo",
                NamespaceProperty = "default"
            },
            Status = new TestStatus()
        };

        var context = new ReconcileContext<TestResource>(
            serviceProvider,
            new TestInformer<TestResource>(),
            new TestQueue<TestResource>(),
            resource,
            CancellationToken.None);

        var result = ReconcileResult.Success<TestResource>(x =>
        {
            x.Add(resource => resource.Status.Message = "updated");
        });

        await Assert.That(() => result.ExecuteAsync(context, CancellationToken.None)).ThrowsNothing();
    }

    [Test]
    public async Task Should_throw_for_wrong_context_type()
    {
        using var server = new TestKubeApiServer();
        var serviceProvider = CreateServiceProvider(server);

        var wrongContext = new ReconcileContext<OtherResource>(
            serviceProvider,
            new TestInformer<OtherResource>(),
            new TestQueue<OtherResource>(),
            new OtherResource
            {
                Metadata = new V1ObjectMeta
                {
                    Name = "wrong",
                    NamespaceProperty = "default"
                }
            },
            CancellationToken.None);

        var result = ReconcileResult.Success<TestResource>(x =>
        {
            x.Add(resource => resource.Status.Message = "updated");
        });

        await Assert.That(() => result.ExecuteAsync(wrongContext, CancellationToken.None)).Throws<InvalidOperationException>();
    }

    private static ServiceProvider CreateServiceProvider(TestKubeApiServer server)
    {
        var services = new ServiceCollection();

        services.AddOperator(x =>
        {
            x.Kubernetes = server.GetKubernetesClientConfiguration();
            x.Namespace = "default";
        });
        return services.BuildServiceProvider();
    }

    [KubernetesEntity(Group = "tests.k8s.io", ApiVersion = "v1", Kind = "TestResource", PluralName = "testresources")]
    private sealed class TestResource : IKubernetesObject<V1ObjectMeta>, IStatus<TestStatus>
    {
        public string ApiVersion { get; set; } = "tests.k8s.io/v1";
        public string Kind { get; set; } = "TestResource";
        public V1ObjectMeta Metadata { get; set; } = new();
        public TestStatus Status { get; set; } = new();
    }

    private sealed class TestStatus
    {
        public string Message { get; set; } = string.Empty;
    }

    [KubernetesEntity(Group = "tests.k8s.io", ApiVersion = "v1", Kind = "OtherResource", PluralName = "otherresources")]
    private sealed class OtherResource : IKubernetesObject<V1ObjectMeta>
    {
        public string ApiVersion { get; set; } = "tests.k8s.io/v1";
        public string Kind { get; set; } = "OtherResource";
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
