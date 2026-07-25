using k8s.Frontman.Domain.Providers;
using k8s.Frontman.Domain.Releases;
using k8s.Operator.Generation;
using k8s.Operator.Reconciler;

namespace k8s.Frontman.Features.Releases;

public static class ReleaseReconciler
{
    public static async Task<IReconcileResult<V1Release>> ReconcileAsync(ReconcileContext<V1Release> context)
    {
        var informer = context.GetInformer<V1Release>();
        var providers = context.GetInformer<V1Provider>();

        var current = informer.Indexer.Get(context.Resource);
        var provider = providers.Indexer.Get(context.Resource.Spec.Provider, context.Resource.Metadata.NamespaceProperty);

        if (provider is null)
        {
            return ReconcileResult.Success<V1Release>(x =>
            {
                UpdateLabels(x, context.Configuration.Name, context.Resource.Spec.Provider);
                x.WithStatus(x =>
                {
                    x.Message = $"Provider '{context.Resource.Spec.Provider}' not found.";
                });
            });
        }

        if (!provider.Status!.Versions.Contains(context.Resource.Spec.Version))
        {
            return ReconcileResult.Requeue<V1Release>(TimeSpan.FromSeconds(30), x =>
            {
                UpdateLabels(x, context.Configuration.Name, context.Resource.Spec.Provider);
                x.WithStatus(x =>
                {
                    x.Message = $"Version '{context.Resource.Spec.Version}' not found.";
                    if (current?.Status?.CurrentVersion != context.Resource.Spec.Version)
                    {
                        x.PreviousVersion = current?.Status?.CurrentVersion ?? string.Empty;
                    }
                });
            });
        }

        return ReconcileResult.Success<V1Release>(x =>
        {
            x.WithStatus(x =>
            {
                x.Message = string.Empty;
                x.CurrentVersion = context.Resource.Spec.Version;
                if (current?.Status?.CurrentVersion != context.Resource.Spec.Version)
                {
                    x.PreviousVersion = current?.Status?.CurrentVersion ?? string.Empty;
                }
            });
        });
    }

    private static void UpdateLabels(IObjectBuilder<V1Release> x, string name, string provider)
    {
        x.WithLabel("managed-by", name);
        x.WithLabel("processed", "true");
        x.WithLabel($"{V1Release.KubeGroup}/provider", provider);
    }
}
