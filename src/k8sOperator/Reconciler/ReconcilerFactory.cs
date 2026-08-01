using k8s.Models;
using k8s.Operator.Informer;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;

namespace k8s.Operator.Reconciler;

public class ReconcilerFactory(SharedInformerFactory informerFactory, IServiceProvider serviceProvider)
{
    private readonly ConcurrentDictionary<Type, IReconciler> _reconcilers = new();
    private readonly IServiceProvider _serviceProvider = serviceProvider;

    public IReconciler Create<T>(ReconcileDelegate reconcile)
        where T : class, IKubernetesObject<V1ObjectMeta>
    {
        var informer = informerFactory.GetInformer<T>();
        var reconciler = ActivatorUtilities.CreateInstance<Reconciler<T>>(_serviceProvider, informer, reconcile);

        if (!_reconcilers.TryAdd(typeof(T), reconciler))
        {
            throw Errors.DuplicateReconcilerRegistration(typeof(T).FullName!);
        }

        return reconciler;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var tasks = _reconcilers.Values.Select(i => i.StartAsync(cancellationToken));
        await Task.WhenAll(tasks);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        var tasks = _reconcilers.Values.Select(i => i.StopAsync(cancellationToken));
        await Task.WhenAll(tasks);
    }
}
