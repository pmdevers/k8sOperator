using k8s.Models;
using k8s.Operator.Informer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace k8s.Operator.Reconciler;

public class ReconcileContext<T>(
    IServiceProvider serviceProvider,
    IInformer<T> informer,
    IWorkQueue<T> queue,
    T resource,
    CancellationToken cancellationToken) : ReconcileContext(serviceProvider, cancellationToken)
    where T : class, IKubernetesObject<V1ObjectMeta>
{
    public override T Resource { get; } = resource;
    public IInformer<T> Informer => informer;
    public IWorkQueue<T> Queue => queue;
    public ILogger<T> TypedLogger => ServiceProvider.GetRequiredService<ILogger<T>>();
    public override ILogger Logger => TypedLogger;

    public override IInformer<TResource> GetInformer<TResource>(string? ns = null)
    {
        var factory = ServiceProvider.GetRequiredService<SharedInformerFactory>();
        return factory.GetInformer<TResource>(ns);
    }
}
