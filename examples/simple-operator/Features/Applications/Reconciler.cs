using k8s.Operator;
using k8s.Operator.Generation;
using k8s.Operator.Reconciler;

namespace simple_operator.Features.Applications;

public static class Reconciler
{
    extension(IHost app)
    {
        public void MapMyAppReconciler() =>
            app.AddReconciler<V1MyApp>(ReconcileAsync);
    }


    public static Task<IReconcileResult> ReconcileAsync(ReconcileContext context)
    {
        var resource = context.GetResource<V1MyApp>();
        var informer = context.GetInformer<V1MyApp>();

        context.Logger.LogInformation("Reconciling MyApp {Name} in namespace {Namespace}",
            resource.Metadata.Name, resource.Metadata.NamespaceProperty);

        // Your reconciliation logic here
        // You can access other resources from the cache
        var allApps = informer.List().Count();

        context.Logger.LogInformation("Total apps in cache: {Count}", allApps);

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
