using k8s.Autorest;
using k8s.Models;
using k8s.Operator.Generation;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Reflection;

namespace k8s.Operator.Reconciler;

public abstract class ReconcileResult<T>(Action<IObjectBuilder<T>>? builder, ReconcilePatchIntent patchIntent = ReconcilePatchIntent.None) : IReconcileResult
    where T : class, IKubernetesObject<V1ObjectMeta>
{
    protected Action<IObjectBuilder<T>>? Builder { get; } = builder;
    protected ReconcilePatchIntent ExplicitPatchIntent { get; } = patchIntent;

    public Task ExecuteAsync(ReconcileContext context, CancellationToken cancellationToken)
    {
        if (context is not ReconcileContext<T> typedContext)
        {
            throw new InvalidOperationException($"Expected {typeof(ReconcileContext<T>).Name} but got {context.GetType().Name}.");
        }

        return ExecuteAsync(typedContext, cancellationToken);
    }

    protected abstract Task ExecuteAsync(ReconcileContext<T> context, CancellationToken cancellationToken);

    internal async Task SaveChangesAsync(ReconcileContext<T> context, Action<IObjectBuilder<T>>? builder, ReconcilePatchIntent patchIntent, CancellationToken cancellationToken)
    {
        if (builder is null)
        {
            return;
        }

        var resourceName = context.Resource.Metadata?.Name;
        if (string.IsNullOrEmpty(resourceName))
        {
            context.Logger.LogWarning("Skipping patch for {Type}: resource has no name", typeof(T).Name);
            return;
        }

        var entityInfo = typeof(T).GetCustomAttribute<KubernetesEntityAttribute>() ??
            throw new InvalidOperationException($"Missing {nameof(KubernetesEntityAttribute)} on {typeof(T).Name}");
        var entityScope = typeof(T).GetCustomAttribute<EntityScopeAttribute>()?.Scope ?? EntityScopeAttribute.Default.Scope;
        var isNamespaced = string.Equals(entityScope, EntityScope.Namespaced.ToString(), StringComparison.Ordinal);

        try
        {
            T latest;
            try
            {
                latest = isNamespaced
                    ? await context.Kubernetes.CustomObjects.GetNamespacedCustomObjectAsync<T>(
                        group: entityInfo.Group,
                        version: entityInfo.ApiVersion,
                        namespaceParameter: context.Resource.Metadata.NamespaceProperty,
                        plural: entityInfo.PluralName,
                        name: resourceName,
                        cancellationToken: cancellationToken)
                    : await context.Kubernetes.CustomObjects.GetClusterCustomObjectAsync<T>(
                        group: entityInfo.Group,
                        version: entityInfo.ApiVersion,
                        plural: entityInfo.PluralName,
                        name: resourceName,
                        cancellationToken: cancellationToken);
            }
            catch (HttpOperationException ex) when (ex.Response.StatusCode == HttpStatusCode.NotFound)
            {
                if (context.Logger.IsEnabled(LogLevel.Information))
                {
                    context.Logger.LogInformation("Resource {Type}/{Name} no longer exists, skipping patch", typeof(T).Name, resourceName);
                }
                return;
            }

            var snapshot = KubernetesJson.Serialize(latest);
            var mutable = KubernetesJson.Deserialize<T>(snapshot)!;
            var updatedResource = KubernetesObjectBuilder.Create(mutable);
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
                await PatchStatusAsync(context, entityInfo, updated, isNamespaced, cancellationToken);
            }

            if (effectivePatchIntent.HasFlag(ReconcilePatchIntent.Spec) || effectivePatchIntent.HasFlag(ReconcilePatchIntent.Metadata))
            {
                await PatchResourceAsync(context, entityInfo, updated, effectivePatchIntent, isNamespaced, cancellationToken);
            }
        }
        catch (HttpOperationException ex) when (ex.Response.StatusCode == HttpStatusCode.NotFound)
        {
            context.Logger.LogInformation("Resource {Type}/{Name} no longer exists, skipping patch", typeof(T).Name, resourceName);
        }
        catch (Exception ex)
        {
            context.Logger.LogError(ex, "Failed to patch resource {ResourceName}", resourceName);
            throw;
        }
    }

    private static async Task PatchStatusAsync(ReconcileContext<T> context, KubernetesEntityAttribute entityInfo, T updated, bool isNamespaced, CancellationToken cancellationToken)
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

        if (isNamespaced)
        {
            await context.Kubernetes.CustomObjects.PatchNamespacedCustomObjectStatusAsync<T>(
                body: new V1Patch(patchBody, V1Patch.PatchType.MergePatch),
                group: entityInfo.Group,
                version: entityInfo.ApiVersion,
                namespaceParameter: updated.Namespace(),
                plural: entityInfo.PluralName,
                name: updated.Name(),
                cancellationToken: cancellationToken);
        }
        else
        {
            await context.Kubernetes.CustomObjects.PatchClusterCustomObjectStatusAsync<T>(
                body: new V1Patch(patchBody, V1Patch.PatchType.MergePatch),
                group: entityInfo.Group,
                version: entityInfo.ApiVersion,
                plural: entityInfo.PluralName,
                name: updated.Name(),
                cancellationToken: cancellationToken);
        }
    }

    private static async Task PatchResourceAsync(ReconcileContext<T> context, KubernetesEntityAttribute entityInfo, T updated, ReconcilePatchIntent patchIntent, bool isNamespaced, CancellationToken cancellationToken)
    {
        var patchResource = new Dictionary<string, object?>();

        if (patchIntent.HasFlag(ReconcilePatchIntent.Spec))
        {
            var spec = typeof(T).GetProperty("Spec")?.GetValue(updated);
            if (spec is not null)
            {
                patchResource["spec"] = spec;
            }
        }

        if (patchIntent.HasFlag(ReconcilePatchIntent.Metadata))
        {
            var metadata = updated.Metadata;
            if (metadata is not null)
            {
                var metadataPatch = new Dictionary<string, object?>();
                if (metadata.Labels is not null)
                {
                    metadataPatch["labels"] = metadata.Labels;
                }

                if (metadata.Annotations is not null)
                {
                    metadataPatch["annotations"] = metadata.Annotations;
                }

                if (metadata.Finalizers is not null)
                {
                    metadataPatch["finalizers"] = metadata.Finalizers;
                }

                if (metadataPatch.Count > 0)
                {
                    patchResource["metadata"] = metadataPatch;
                }
            }
        }

        if (patchResource.Count == 0)
        {
            return;
        }

        var patchBody = KubernetesJson.Serialize(patchResource);

        if (isNamespaced)
        {
            await context.Kubernetes.CustomObjects.PatchNamespacedCustomObjectAsync<T>(
                body: new V1Patch(patchBody, V1Patch.PatchType.MergePatch),
                group: entityInfo.Group,
                version: entityInfo.ApiVersion,
                namespaceParameter: updated.Namespace(),
                plural: entityInfo.PluralName,
                name: updated.Name(),
                cancellationToken: cancellationToken);
        }
        else
        {
            await context.Kubernetes.CustomObjects.PatchClusterCustomObjectAsync<T>(
                body: new V1Patch(patchBody, V1Patch.PatchType.MergePatch),
                group: entityInfo.Group,
                version: entityInfo.ApiVersion,
                plural: entityInfo.PluralName,
                name: updated.Name(),
                cancellationToken: cancellationToken);
        }
    }
}
