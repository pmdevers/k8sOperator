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
    private readonly ILogger<T> _typedLogger = serviceProvider.GetRequiredService<ILogger<T>>();

    public override T Resource { get; } = resource;
    public IInformer<T> Informer => informer;
    public IWorkQueue<T> Queue => queue;
    public ILogger<T> TypedLogger => _typedLogger;
    public override ILogger Logger => _typedLogger;

    public override IInformer<TResource> GetInformer<TResource>(string? ns = null)
    {
        var factory = ServiceProvider.GetRequiredService<SharedInformerFactory>();
        return factory.GetInformer<TResource>(ns);
    }
}
