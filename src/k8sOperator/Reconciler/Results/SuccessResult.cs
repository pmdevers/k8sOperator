using k8s.Models;
using k8s.Operator.Generation;

#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace k8s.Operator.Reconciler;

public sealed class SuccessResult<T>(Action<IObjectBuilder<T>>? builder, ReconcilePatchIntent patchIntent = ReconcilePatchIntent.None)
    : ReconcileResult<T>(builder, patchIntent)
     where T : class, IKubernetesObject<V1ObjectMeta>
{
    protected override Task ExecuteAsync(ReconcileContext<T> context, CancellationToken cancellationToken)
    {
        return SaveChangesAsync(context, Builder, ExplicitPatchIntent, cancellationToken);
    }
}
#pragma warning restore IDE0130 // Namespace does not match folder structure
