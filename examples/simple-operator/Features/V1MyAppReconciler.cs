using k8s.Operator.Generation;
using k8s.Operator.Reconciler;
using simple_operator;
using simple_operator.Domain;

namespace simple_operator.Features;

public static class V1MyAppReconciler
{
    public static Task<IReconcileResult> ReconcileAsync(ReconcileContext context)
    {
        var resource = context.GetResource<V1MyApp>();
        var informer = context.GetInformer<V1MyApp>();

        context.Logger.ReconcilingMyApp(resource.Metadata.Name, resource.Metadata.NamespaceProperty);

        // Your reconciliation logic here
        // You can access other resources from the cache
        var allApps = informer.List().Count();

        context.Logger.TotalAppsInCache(allApps);

        return Task.FromResult(ReconcileResult.Success<V1MyApp>(x =>
        {
            x.WithLabel("managed-by", "simple-operator");
            x.WithLabel("processed", "true");
            x.WithStatus(x =>
            {
                x.Phase = "Reconciling";
                x.ReadyReplicas = resource.Spec?.Replicas ?? 0;
            });
        }));
    }
}
