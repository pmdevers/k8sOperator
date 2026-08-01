using k8s.Models;
using k8s.Operator.Generation;

#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace k8s.Operator.Reconciler;

public static class ReconcileResult
{
    public static IReconcileResult Requeue<T>(TimeSpan delay, Action<IObjectBuilder<T>>? builder = null, ReconcilePatchIntent patchIntent = ReconcilePatchIntent.None)
        where T : class, IKubernetesObject<V1ObjectMeta>
    {
        return new RequeueResult<T>(delay, builder, patchIntent);
    }

    public static IReconcileResult Success<T>(Action<IObjectBuilder<T>>? action = null, ReconcilePatchIntent patchIntent = ReconcilePatchIntent.None)
         where T : class, IKubernetesObject<V1ObjectMeta>
    {
        return new SuccessResult<T>(action, patchIntent);
    }
}
#pragma warning restore IDE0130 // Namespace does not match folder structure
