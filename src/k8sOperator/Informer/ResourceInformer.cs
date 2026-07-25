using k8s.Models;
using Microsoft.Extensions.Logging;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace k8s.Operator.Informer;

public class ResourceInformer<TResource>(
    IKubernetes client,
    string? ns,
    IIndexer<TResource> indexer,
    JsonSerializerOptions serializerOptions,
    ILogger<ResourceInformer<TResource>> logger,
    TimeSpan? resyncPeriod = null)
    : IInformer<TResource>, IInternalInformer
    where TResource : IKubernetesObject<V1ObjectMeta>
{

    private readonly TimeSpan _resyncPeriod = resyncPeriod ?? TimeSpan.FromMinutes(10);

    public event Action<TResource, CancellationToken>? OnAdd;
    public event Action<TResource?, TResource, CancellationToken>? OnUpdate;
    public event Action<TResource, CancellationToken>? OnDelete;

    public IIndexer<TResource> Indexer => indexer;
    public IEnumerable<TResource> List() => indexer.List();

    private readonly KubernetesEntityAttribute _entityInfo = typeof(TResource).GetCustomAttribute<KubernetesEntityAttribute>()
            ?? throw new InvalidOperationException($"Type {typeof(TResource).Name} must have KubernetesEntityAttribute");

    private volatile bool _synced;
    private string? _lastResourceVersion;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var list = await ListAsync(cancellationToken);
        indexer.Replace(list.Items);
        _lastResourceVersion = list.ResourceVersion();
        _synced = true;

        foreach (var item in list.Items)
        {
            OnAdd?.Invoke(item, cancellationToken);
        }

        _ = Task.Run(() => WatchLoop(cancellationToken), cancellationToken);
    }

    public Task<bool> WaitForSyncAsync(CancellationToken cancellationToken)
        => Task.FromResult(_synced);

    public Task StopAsync(CancellationToken cancellationToken)
        => Task.CompletedTask;

    private async Task<KubernetesList<TResource>> ListAsync(CancellationToken cancellationToken)
    {
        if (ns != null)
        {
            return await client.CustomObjects.ListNamespacedCustomObjectAsync<KubernetesList<TResource>>(
                group: _entityInfo.Group,
                version: _entityInfo.ApiVersion,
                plural: _entityInfo.PluralName,
                namespaceParameter: ns,
                allowWatchBookmarks: true,
                labelSelector: "",
                cancellationToken: cancellationToken
                );
        }
        else
        {
            return await client.CustomObjects.ListClusterCustomObjectAsync<KubernetesList<TResource>>(
                group: _entityInfo.Group,
                version: _entityInfo.ApiVersion,
                plural: _entityInfo.PluralName,
                allowWatchBookmarks: true,
                labelSelector: "",
                cancellationToken: cancellationToken
            );
        }
    }
    private async Task WatchLoop(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var watcher = GetWatchStream(cancellationToken);
                await foreach (var evt in watcher)
                {
                    // Update last seen resource version
                    if (evt.Object?.Metadata?.ResourceVersion != null)
                    {
                        _lastResourceVersion = evt.Object.Metadata.ResourceVersion;
                    }

                    if (evt.Object is null) continue;

                    switch (evt.Type)
                    {
                        case WatchEventType.Added:
                            indexer.AddOrUpdate(evt.Object);
                            OnAdd?.Invoke(evt.Object, cancellationToken);
                            break;
                        case WatchEventType.Modified:
                            var oldObj = indexer.Get(evt.Object);
                            indexer.AddOrUpdate(evt.Object);
                            OnUpdate?.Invoke(oldObj, evt.Object, cancellationToken);
                            break;
                        case WatchEventType.Deleted:
                            indexer.Delete(evt.Object);
                            OnDelete?.Invoke(evt.Object, cancellationToken);
                            break;
                        default:
                            // Ignore unknown event types
                            break;
                    }
                }
            }
            catch when (!cancellationToken.IsCancellationRequested)
            {
                // Log and retry watch on error
                await Task.Delay(_resyncPeriod, cancellationToken);
            }
        }
    }

    private async IAsyncEnumerable<WatchEvent<TResource>> GetWatchStream([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        IAsyncEnumerable<(WatchEventType, object)> watchStream;

        if (ns != null)
        {
            // Watch namespace-scoped resources
            watchStream = client.CustomObjects.WatchListNamespacedCustomObjectAsync(
                group: _entityInfo.Group,
                version: _entityInfo.ApiVersion,
                plural: _entityInfo.PluralName,
                namespaceParameter: ns,
                allowWatchBookmarks: true,
                resourceVersion: _lastResourceVersion,
                labelSelector: "",
                timeoutSeconds: (int)TimeSpan.FromMinutes(60).TotalSeconds,
                cancellationToken: cancellationToken);
        }
        else
        {
            // Watch cluster-scoped resources
            watchStream = client.CustomObjects.WatchListClusterCustomObjectAsync(
                group: _entityInfo.Group,
                version: _entityInfo.ApiVersion,
                plural: _entityInfo.PluralName,
                allowWatchBookmarks: true,
                resourceVersion: _lastResourceVersion,
                labelSelector: "",
                timeoutSeconds: (int)TimeSpan.FromMinutes(60).TotalSeconds,
                cancellationToken: cancellationToken);
        }

        await foreach (var (type, item) in watchStream)
        {
            var rawJson = ((JsonElement)item).GetRawText();

            if (!TryDeserialize(rawJson, type, out var resource))
            {
                continue;
            }

            yield return new()
            {
                Type = type,
                Object = resource
            };
        }
    }

    private bool TryDeserialize(string rawJson, WatchEventType type, out TResource resource)
    {
        try
        {
            var value = JsonSerializer.Deserialize<TResource>(rawJson, serializerOptions);
            if (value is null)
            {
                logger.LogWarning("Deserializer returned null for watch event {EventType} on {ResourceType}", type, typeof(TResource).Name);
                resource = default!;
                return false;
            }

            resource = value;
            return true;
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Failed to deserialize watch event {EventType} for {ResourceType}. Payload: {Payload}", type, typeof(TResource).Name, rawJson);
            resource = default!;
            return false;
        }
    }
}
