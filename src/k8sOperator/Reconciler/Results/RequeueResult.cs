using k8s.Models;
using k8s.Operator.Generation;

#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace k8s.Operator.Reconciler;

public sealed class RequeueResult<T>(TimeSpan? delay = null, Action<IObjectBuilder<T>>? builder = null, ReconcilePatchIntent patchIntent = ReconcilePatchIntent.None) : ReconcileResult<T>(builder, patchIntent)
     where T : class, IKubernetesObject<V1ObjectMeta>
{
    protected override async Task ExecuteAsync(ReconcileContext<T> context, CancellationToken cancellationToken)
    {
        await SaveChangesAsync(context, Builder, ExplicitPatchIntent, cancellationToken);
        await context.Queue.Requeue(context.Resource, delay, cancellationToken);
    }
}
#pragma warning restore IDE0130 // Namespace does not match folder structure
