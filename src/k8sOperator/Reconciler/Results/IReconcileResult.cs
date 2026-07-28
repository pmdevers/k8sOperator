namespace k8s.Operator.Reconciler;

public interface IReconcileResult
{
    Task ExecuteAsync(ReconcileContext context, CancellationToken cancellationToken);
}
