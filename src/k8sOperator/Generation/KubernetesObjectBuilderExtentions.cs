using k8s.Models;
using k8s.Operator.Reconciler;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace k8s.Operator.Generation;

public static partial class KubernetesObjectBuilderExtensions
{
    extension<T>(IObjectBuilder<T> builder)
        where T : IMetadata<V1ObjectMeta>
    {
        public IObjectBuilder<T> WithName(string name)
        {
            builder.Add(x =>
            {
                x.Metadata.Name = name;
            });
            return builder;
        }
        public IObjectBuilder<T> WithNamespace(string ns)
        {
            builder.Add(x =>
            {
                x.Metadata.SetNamespace(ns);
            });
            return builder;
        }
        public IObjectBuilder<T> WithAnnotation(string key, string value)
        {
            builder.TrackPatchIntent(ReconcilePatchIntent.Metadata);
            builder.Add(x =>
            {
                x.Metadata.Annotations ??= new Dictionary<string, string>();
                x.Metadata.Annotations[key.ToLowerInvariant()] = value;
            });
            return builder;
        }
        public IObjectBuilder<T> WithLabel(string key, string value)
        {
            builder.TrackPatchIntent(ReconcilePatchIntent.Metadata);
            builder.Add(x =>
            {
                x.Metadata.Labels ??= new Dictionary<string, string>();
                x.Metadata.Labels[key.ToLowerInvariant()] = value;
            });
            return builder;
        }
        public IObjectBuilder<T> WithFinalizer(string finalizer)
        {
            builder.TrackPatchIntent(ReconcilePatchIntent.Metadata);
            builder.Add(x =>
            {
                x.Metadata.Finalizers ??= [];
                if (!x.Metadata.Finalizers.Contains(finalizer))
                {
                    x.Metadata.Finalizers.Add(finalizer);
                }
            });
            return builder;
        }
        public IObjectBuilder<T> RemoveFinalizer(string finalizer)
        {
            builder.TrackPatchIntent(ReconcilePatchIntent.Metadata);
            builder.Add(x =>
            {
                x.Metadata.Finalizers?.Remove(finalizer);
            });
            return builder;
        }
        public IObjectBuilder<T> WithOwnerReference(IKubernetesObject<V1ObjectMeta> owner)
        {
            builder.TrackPatchIntent(ReconcilePatchIntent.Metadata);
            builder.Add(x =>
            {
                x.Metadata.OwnerReferences ??= [];
                var ownerRef = new V1OwnerReference
                {
                    ApiVersion = owner.ApiVersion,
                    Kind = owner.Kind,
                    Name = owner.Metadata.Name,
                    Uid = owner.Metadata.Uid,
                    BlockOwnerDeletion = true,
                    Controller = true
                };
                if (!x.Metadata.OwnerReferences.Any(r => r.Uid == ownerRef.Uid))
                {
                    x.Metadata.OwnerReferences.Add(ownerRef);
                }
            });
            return builder;
        }
    }

    extension(Type type)
    {
        public bool IsNullable()
        {
            return !type.IsValueType ||
                (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>));
        }
    }
}
