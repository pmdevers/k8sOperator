using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using k8s.Models;
using k8s.Operator.Informer;
using Microsoft.VSDiagnostics;

namespace k8s.Operator.Benchmarks;
[SimpleJob]
[CPUUsageDiagnoser]
public class InformerBenchmarks
{
    private InMemoryIndexer<V1Pod>? _indexer;
    private List<V1Pod>? _pods;
    [GlobalSetup]
    public void Setup()
    {
        _indexer = new InMemoryIndexer<V1Pod>();
        _pods = new List<V1Pod>();
        // Create a set of test pods
        for (int i = 0; i < 100; i++)
        {
            _pods.Add(new V1Pod { ApiVersion = "v1", Kind = "Pod", Metadata = new V1ObjectMeta { Name = $"pod-{i}", NamespaceProperty = i % 5 == 0 ? "default" : $"namespace-{i % 10}", Uid = $"uid-{i}" }, Spec = new V1PodSpec { Containers = new List<V1Container> { new V1Container { Name = "container", Image = $"image:{i}" } } }, Status = new V1PodStatus { Phase = "Running" } });
        }

        // Pre-populate indexer
        _indexer?.Replace(_pods);
    }

    [Benchmark(Description = "Indexer.Replace with 100 items")]
    public void ReplaceIndexer()
    {
        var indexer = new InMemoryIndexer<V1Pod>();
        indexer.Replace(_pods!);
    }

    [Benchmark(Description = "Indexer.AddOrUpdate single item")]
    public void AddToIndexer()
    {
        _indexer!.AddOrUpdate(new V1Pod { Metadata = new V1ObjectMeta { Name = "new-pod", NamespaceProperty = "default", Uid = "new-uid" } });
    }

    [Benchmark(Description = "Indexer.AddOrUpdate existing item")]
    public void UpdateIndexer()
    {
        var pod = _pods![0];
        var updated = new V1Pod
        {
            Metadata = new V1ObjectMeta
            {
                Name = pod.Metadata.Name,
                NamespaceProperty = pod.Metadata.NamespaceProperty,
                Uid = pod.Metadata.Uid
            },
            Status = new V1PodStatus
            {
                Phase = "Terminating"
            }
        };
        _indexer!.AddOrUpdate(updated);
    }

    [Benchmark(Description = "Indexer.Delete single item")]
    public void DeleteFromIndexer()
    {
        var pod = _pods![99];
        _indexer!.Delete(pod);
    }

    [Benchmark(Description = "Indexer.List all items")]
    public void ListFromIndexer()
    {
        var items = _indexer!.List();
        var count = items.Count();
    }

    [Benchmark(Description = "Indexer.Get by name and namespace")]
    public void GetByNameAndNamespace()
    {
        var item = _indexer!.Get("pod-0", "default");
    }

    [Benchmark(Description = "Indexer.Get by object")]
    public void GetByObject()
    {
        var pod = _pods![0];
        var item = _indexer!.Get(pod);
    }

    [Benchmark(Description = "Create new InMemoryIndexer")]
    public void CreateIndexer()
    {
        var indexer = new InMemoryIndexer<V1Pod>();
    }

    [Benchmark(Description = "WatchEvent creation")]
    public void CreateWatchEvent()
    {
        var pod = _pods![0];
        var watchEvent = new WatchEvent<V1Pod>
        {
            Type = WatchEventType.Added,
            Object = pod
        };
    }
}
