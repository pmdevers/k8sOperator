using k8s.Models;
using k8s.Operator.Configuration;
using k8s.Operator.Informer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace k8s.Operator.Reconciler;

public abstract class ReconcileContext(IServiceProvider serviceProvider, CancellationToken cancellationToken)
{
    public IServiceProvider ServiceProvider { get; } = serviceProvider;
    public abstract object Resource { get; }
    public abstract ILogger Logger { get; }
    public IKubernetes Kubernetes => ServiceProvider.GetRequiredService<IKubernetes>();
    public OperatorOptions Configuration => ServiceProvider.GetRequiredService<IOptions<OperatorOptions>>().Value;
    public CancellationToken CancellationToken { get; } = cancellationToken;

    public TResource GetResource<TResource>()
        where TResource : class
        => Resource as TResource
            ?? throw new InvalidCastException($"Cannot cast resource {Resource.GetType().Name} to {typeof(TResource).Name}.");

    public abstract IInformer<TResource> GetInformer<TResource>(string? ns = null)
        where TResource : IKubernetesObject<V1ObjectMeta>;
}
