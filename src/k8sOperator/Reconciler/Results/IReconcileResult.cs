using k8s.Models;

namespace k8s.Operator.Reconciler;

public interface IReconcileResult
{
}

public interface IReconcileResult<T> : IReconcileResult
{
    public abstract Task ExecuteAsync(ReconcileContext<T> context, CancellationToken cancellationToken);
}
