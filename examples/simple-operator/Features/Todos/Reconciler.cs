using k8s.Operator;
using k8s.Operator.Reconciler;

namespace simple_operator.Features.Todos;

public static class Reconciler
{
    extension(IHost app)
    {
        public void MapTodoItemReconciler() =>
            app.AddReconciler<V1TodoItem>(ReconcileAsync);
    }

    public static Task<IReconcileResult> ReconcileAsync(ReconcileContext context)
    {
        var resource = context.GetResource<V1TodoItem>();

        if (resource.Status is null || resource.Status.ReconciliationCount == 0)
            return Task.FromResult(ReconcileResult.Success<V1TodoItem>(x =>
            {
                x.WithStatus(x =>
                {
                    x.State = "in-progress";
                    x.Message = "Todo item is being processed.";
                    x.ReconciliationCount++;
                });
            }));

        if (resource.Status?.ReconciliationCount <= 3)
        {
            return Task.FromResult(ReconcileResult.Success<V1TodoItem>(x =>
            {
                x.WithStatus(x =>
                {
                    x.State = "completed";
                    x.CompletedAt = DateTime.UtcNow;
                    x.Message = "Todo item has been completed.";
                    x.ReconciliationCount++;
                });
            }));
        }
        else
        {
            return Task.FromResult(ReconcileResult.Success<V1TodoItem>(x =>
            {
                x.WithStatus(x => x.Message = $"Todo item has been reconciled {resource.Status?.ReconciliationCount} times.");
            }));
        }
    }
}
