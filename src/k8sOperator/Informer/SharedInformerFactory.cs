using k8s.Models;
using k8s.Operator.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using System.Text.Json;

namespace k8s.Operator.Informer;
public class InformerFactory<T>(SharedInformerFactory factory, IOptions<OperatorOptions> config) : IInformer<T>
    where T : IKubernetesObject<V1ObjectMeta>
{
    private readonly IInformer<T> _informer = factory.GetInformer<T>(config.Value.Namespace);
    public IIndexer<T> Indexer => _informer.Indexer;

    public event Action<T, CancellationToken> OnAdd
    {
        add
        {
            _informer.OnAdd += value;
        }

        remove
        {
            _informer.OnAdd -= value;
        }
    }

    public event Action<T?, T, CancellationToken> OnUpdate
    {
        add
        {
            _informer.OnUpdate += value;
        }

        remove
        {
            _informer.OnUpdate -= value;
        }
    }

    public event Action<T, CancellationToken> OnDelete
    {
        add
        {
            _informer.OnDelete += value;
        }

        remove
        {
            _informer.OnDelete -= value;
        }
    }

    public IEnumerable<T> List()
    {
        return _informer.List();
    }
}

public class SharedInformerFactory(IKubernetes kubernetes, JsonSerializerOptions serializerOptions, IServiceProvider serviceProvider)
{
    private readonly ConcurrentDictionary<Type, IInternalInformer> _informers = new();
    private readonly IServiceProvider _serviceProvider = serviceProvider;

    public IEnumerable<Type> AllTypes() => _informers.Keys;

    public IInformer<TResource> GetInformer<TResource>(string? ns = null, TimeSpan? resyncPeriod = null)
        where TResource : IKubernetesObject<V1ObjectMeta>
    {
        var type = typeof(TResource);

        var informer = _informers.GetOrAdd(type, _ =>
        {
            var cache = new InMemoryIndexer<TResource>();
            var logger = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions
                .GetRequiredService<Microsoft.Extensions.Logging.ILogger<ResourceInformer<TResource>>>(_serviceProvider);
            return new ResourceInformer<TResource>(kubernetes, ns, cache, serializerOptions, logger, resyncPeriod);
        });

        return (IInformer<TResource>)informer;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var tasks = _informers.Values.Select(i => i.StartAsync(cancellationToken));
        await Task.WhenAll(tasks);
    }

    public async Task<bool> WaitForCacheSyncAsync(CancellationToken cancellationToken)
    {
        var tasks = _informers.Values.Select(i => i.WaitForSyncAsync(cancellationToken));
        var results = await Task.WhenAll(tasks);
        return results.All(r => r);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        var tasks = _informers.Values.Select(i => i.StopAsync(cancellationToken));
        await Task.WhenAll(tasks);
    }
}
