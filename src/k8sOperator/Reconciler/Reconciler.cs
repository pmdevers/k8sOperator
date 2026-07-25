using k8s.Models;
using k8s.Operator.Generation;
using k8s.Operator.Informer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Reflection;

namespace k8s.Operator.Reconciler;

public interface IReconcileResult
{
}

[Flags]
public enum ReconcilePatchIntent
{
    None = 0,
    Status = 1,
    Resource = 2,
    StatusAndResource = Status | Resource
}

public interface IReconcileResult<T> : IReconcileResult
{
    public abstract Task ExecuteAsync(ReconcileContext<T> context, CancellationToken cancellationToken);
}

public abstract class ReconcileResult<T>(Action<IObjectBuilder<T>>? builder, ReconcilePatchIntent patchIntent) : IReconcileResult<T>
    where T : IKubernetesObject<V1ObjectMeta>
{
    protected Action<IObjectBuilder<T>>? Builder { get; } = builder;
    protected ReconcilePatchIntent ExplicitPatchIntent { get; } = patchIntent;

    public abstract Task ExecuteAsync(ReconcileContext<T> context, CancellationToken cancellationToken);

    internal async Task SaveChangesAsync(ReconcileContext<T> context, Action<IObjectBuilder<T>>? builder, ReconcilePatchIntent patchIntent, CancellationToken cancellationToken)
    {
        if (builder is null)
        {
            return;
        }

        var entityInfo = typeof(T).GetCustomAttribute<KubernetesEntityAttribute>() ??
            throw new InvalidOperationException($"Missing {nameof(KubernetesEntityAttribute)} on {typeof(T).Name}");

        try
        {
            var latest = await context.Kubernetes.CustomObjects.GetNamespacedCustomObjectAsync<T>(
                group: entityInfo.Group,
                version: entityInfo.ApiVersion,
                namespaceParameter: context.Resource.Metadata.NamespaceProperty,
                plural: entityInfo.PluralName,
                name: context.Resource.Metadata.Name,
                cancellationToken: cancellationToken);

            //var mutable = KubernetesJson.Deserialize<T>(KubernetesJson.Serialize(latest))!;

            var updatedResource = KubernetesObjectBuilder.Create(latest);
            builder(updatedResource);
            var updated = updatedResource.Build();

            var effectivePatchIntent = updatedResource.PatchIntent == ReconcilePatchIntent.None
                ? patchIntent
                : updatedResource.PatchIntent;

            if (effectivePatchIntent == ReconcilePatchIntent.None)
            {
                return;
            }

            if (effectivePatchIntent.HasFlag(ReconcilePatchIntent.Status))
            {
                await PatchStatusAsync(context, entityInfo, updated, cancellationToken);
            }

            if (effectivePatchIntent.HasFlag(ReconcilePatchIntent.Resource))
            {
                await PatchResourceAsync(context, entityInfo, updated, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            context.Logger.LogError(ex, "Failed to patch resource {ResourceName}", context.Resource.Name());
            throw;
        }
    }

    private static async Task PatchStatusAsync(ReconcileContext<T> context, KubernetesEntityAttribute entityInfo, T updated, CancellationToken cancellationToken)
    {
        var status = typeof(T).GetProperty("Status")?.GetValue(updated);
        if (status is null)
        {
            return;
        }

        var patchBody = KubernetesJson.Serialize(new Dictionary<string, object?>
        {
            ["status"] = status
        });

        await context.Kubernetes.CustomObjects.PatchNamespacedCustomObjectStatusAsync<T>(
            body: new V1Patch(patchBody, V1Patch.PatchType.MergePatch),
            group: entityInfo.Group,
            version: entityInfo.ApiVersion,
            namespaceParameter: updated.Namespace(),
            plural: entityInfo.PluralName,
            name: updated.Name(),
            cancellationToken: cancellationToken);
    }

    private static async Task PatchResourceAsync(ReconcileContext<T> context, KubernetesEntityAttribute entityInfo, T updated, CancellationToken cancellationToken)
    {
        var patchResource = new Dictionary<string, object?>();

        var spec = typeof(T).GetProperty("Spec")?.GetValue(updated);
        if (spec is not null)
        {
            patchResource["spec"] = spec;
        }

        var metadata = updated.Metadata;
        if (metadata is not null)
        {
            patchResource["metadata"] = new Dictionary<string, object?>
            {
                ["labels"] = metadata.Labels,
                ["annotations"] = metadata.Annotations,
                ["finalizers"] = metadata.Finalizers
            };
        }

        if (patchResource.Count == 0)
        {
            return;
        }

        var patchBody = KubernetesJson.Serialize(patchResource);

        await context.Kubernetes.CustomObjects.PatchNamespacedCustomObjectAsync<T>(
            body: new V1Patch(patchBody, V1Patch.PatchType.MergePatch),
            group: entityInfo.Group,
            version: entityInfo.ApiVersion,
            namespaceParameter: updated.Namespace(),
            plural: entityInfo.PluralName,
            name: updated.Name(),
            cancellationToken: cancellationToken);
    }
}

public static class ReconcileResult
{
    public static IReconcileResult<T> Requeue<T>(TimeSpan delay, Action<IObjectBuilder<T>>? builder = null, ReconcilePatchIntent patchIntent = ReconcilePatchIntent.StatusAndResource)
        where T : IKubernetesObject<V1ObjectMeta>
    {
        return new RequeueResult<T>(delay, builder, patchIntent);
    }

    public static IReconcileResult<T> Success<T>(Action<IObjectBuilder<T>> action, ReconcilePatchIntent patchIntent = ReconcilePatchIntent.StatusAndResource)
         where T : IKubernetesObject<V1ObjectMeta>
    {
        return new SuccessResult<T>(action, patchIntent);
    }
}

public sealed class SuccessResult<T>(Action<IObjectBuilder<T>> builder, ReconcilePatchIntent patchIntent) : ReconcileResult<T>(builder, patchIntent)
     where T : IKubernetesObject<V1ObjectMeta>
{
    public override Task ExecuteAsync(ReconcileContext<T> context, CancellationToken cancellationToken)
    {
        return SaveChangesAsync(context, Builder, ExplicitPatchIntent, cancellationToken);
    }
}

public sealed class RequeueResult<T>(TimeSpan? delay = null, Action<IObjectBuilder<T>>? builder = null, ReconcilePatchIntent patchIntent = ReconcilePatchIntent.StatusAndResource) : ReconcileResult<T>(builder, patchIntent)
     where T : IKubernetesObject<V1ObjectMeta>
{
    public override async Task ExecuteAsync(ReconcileContext<T> context, CancellationToken cancellationToken)
    {
        await SaveChangesAsync(context, Builder, ExplicitPatchIntent, cancellationToken);
        await context.Queue.Requeue(context.Resource, delay, cancellationToken);
    }
}

public delegate Task<IReconcileResult<T>> ReconcileDelegate<T>(ReconcileContext<T> ctx);

public class Reconciler<T> : IReconciler
    where T : IKubernetesObject<V1ObjectMeta>
{
    private readonly ReconcileDelegate<T> _reconcile;
    private CancellationTokenSource? _cts;

    public Reconciler(
        IInformer<T> informer,
        IWorkQueue<T> queue,
        IServiceProvider serviceProvider,
        ReconcileDelegate<T> reconcile)
    {
        informer.OnAdd += async (w, ct) => await queue.EnqueueAsync(w, ct);
        informer.OnUpdate += async (_, newW, ct) => await queue.EnqueueAsync(newW, ct);
        informer.OnDelete += async (w, ct) => await queue.EnqueueAsync(w, ct);
        Informer = informer;
        Queue = queue;
        Logger = serviceProvider.GetRequiredService<ILogger<T>>();
        Services = serviceProvider;
        _reconcile = reconcile;

    }
    public IInformer<T> Informer { get; }
    public IWorkQueue<T> Queue { get; }
    public ILogger<T> Logger { get; }
    public IServiceProvider Services { get; }

    public async Task StartAsync(CancellationToken token)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(token);
        Logger.LogInformation("Reconciler started.");

        while (!_cts.IsCancellationRequested)
        {
            try
            {
                var resource = await Queue.DequeueAsync(_cts.Token);
                using var scope = Services.CreateScope();
                var context = new ReconcileContext<T>(scope.ServiceProvider, Informer, Queue, resource, _cts.Token);

                context.Logger.LogInformation("Reconciling {Type} - {Name}", typeof(T).Name, context.Resource.Metadata.Name);

                var result = await _reconcile(context);

                await result.ExecuteAsync(context, _cts.Token);

                context.Logger.LogInformation("Finished reconciling {Type} - {Name}", typeof(T).Name, context.Resource.Metadata.Name);
            }
            catch (OperationCanceledException)
            {
                // Graceful shutdown
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error occurred while reconciling resource {ResourceName}", typeof(T).Name);
            }
        }

        Logger.LogInformation("Reconciler stopped.");
    }




    public Task StopAsync(CancellationToken token)
    {
        _cts?.Cancel();
        _cts?.Dispose();
        return Task.CompletedTask;
    }
}
