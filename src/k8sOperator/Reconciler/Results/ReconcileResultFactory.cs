using k8s.Models;
using k8s.Operator.Generation;

namespace k8s.Operator.Reconciler;

public static class ReconcileResult
{
    public static IReconcileResult<T> Requeue<T>(TimeSpan delay, Action<IObjectBuilder<T>>? builder = null, ReconcilePatchIntent patchIntent = ReconcilePatchIntent.None)
        where T : IKubernetesObject<V1ObjectMeta>
    {
        return new RequeueResult<T>(delay, builder, patchIntent);
    }

    public static IReconcileResult<T> Success<T>(Action<IObjectBuilder<T>> action, ReconcilePatchIntent patchIntent = ReconcilePatchIntent.None)
         where T : IKubernetesObject<V1ObjectMeta>
    {
        return new SuccessResult<T>(action, patchIntent);
    }
}
