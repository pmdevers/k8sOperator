using k8s.Models;
using k8s.Operator.Informer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace k8s.Operator.Reconciler;

public delegate Task<IReconcileResult> ReconcileDelegate(ReconcileContext ctx);

public class Reconciler<T> : IReconciler
    where T : class, IKubernetesObject<V1ObjectMeta>
{
    private readonly ReconcileDelegate _reconcile;
    private CancellationTokenSource? _cts;

    public Reconciler(
        IInformer<T> informer,
        IWorkQueue<T> queue,
        ILogger<T> logger,
        IServiceProvider serviceProvider,
        ReconcileDelegate reconcile)
    {
        informer.OnAdd += async (w, ct) => await queue.EnqueueAsync(w, ct);
        informer.OnUpdate += async (_, newW, ct) => await queue.EnqueueAsync(newW, ct);
        informer.OnDelete += async (w, ct) => await queue.EnqueueAsync(w, ct);
        Informer = informer;
        Queue = queue;
        Logger = logger;
        Services = serviceProvider;
        _reconcile = reconcile;

    }
    public IInformer<T> Informer { get; }
    public IWorkQueue<T> Queue { get; }
    public ILogger<T> Logger { get; }
    public IServiceProvider Services { get; }

    public async Task StartAsync(CancellationToken token)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(token);
        Logger.LogInformation("Reconciler started.");

        while (!_cts.IsCancellationRequested)
        {
            string? contextResourceName = null;
            try
            {
                var resource = await Queue.DequeueAsync(_cts.Token);
                using var scope = Services.CreateScope();

                var context = new ReconcileContext<T>(scope.ServiceProvider, Informer, Queue, resource, _cts.Token);
                contextResourceName = context.Resource.Metadata?.Name;

                if (Logger.IsEnabled(LogLevel.Information))
                {
                    Logger.LogInformation("Starting reconciliation for {Type} - {Name}", typeof(T).Name, contextResourceName);
                    Logger.LogInformation("Reconciling {Type} - {Name}", typeof(T).Name, contextResourceName);
                }

                var result = await _reconcile(context);

                await result.ExecuteAsync(context, _cts.Token);

                if (Logger.IsEnabled(LogLevel.Information))
                {
                    Logger.LogInformation("Finished reconciliation for {Type} - {Name}", typeof(T).Name, contextResourceName);
                }
            }
            catch (OperationCanceledException)
            {
                // Graceful shutdown
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error occurred while reconciling {ResourceType} {ResourceName}", typeof(T).Name, contextResourceName);
            }
        }

        Logger.LogInformation("Reconciler stopped.");
    }




    public Task StopAsync(CancellationToken token)
    {
        _cts?.Cancel();
        _cts?.Dispose();
        return Task.CompletedTask;
    }
}
