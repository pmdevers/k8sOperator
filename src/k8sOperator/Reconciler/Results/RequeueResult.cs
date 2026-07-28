using k8s.Models;
using k8s.Operator.Generation;

namespace k8s.Operator.Reconciler;

public sealed class RequeueResult<T>(TimeSpan? delay = null, Action<IObjectBuilder<T>>? builder = null, ReconcilePatchIntent patchIntent = ReconcilePatchIntent.None) : ReconcileResult<T>(builder, patchIntent)
     where T : IKubernetesObject<V1ObjectMeta>
{
    public override async Task ExecuteAsync(ReconcileContext<T> context, CancellationToken cancellationToken)
    {
        await SaveChangesAsync(context, Builder, ExplicitPatchIntent, cancellationToken);
        await context.Queue.Requeue(context.Resource, delay, cancellationToken);
    }
}
