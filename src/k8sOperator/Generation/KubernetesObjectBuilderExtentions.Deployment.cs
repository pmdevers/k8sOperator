using k8s.Models;

namespace k8s.Operator.Generation;

public static partial class KubernetesObjectBuilderExtensions
{
    extension<T>(IObjectBuilder<T> builder)
        where T : V1Deployment
    {
        public IObjectBuilder<T> WithSpec(Action<IObjectBuilder<V1DeploymentSpec>> customize)
        {
            builder.Add(x =>
            {
                x.Spec ??= new V1DeploymentSpec();
                var specBuilder = ObjectBuilder.Create(x.Spec);
                customize(specBuilder);
                x.Spec = specBuilder.Build();
            });
            return builder;
        }
    }

    extension<T>(IObjectBuilder<T> builder)
        where T : V1DeploymentSpec
    {
        public IObjectBuilder<T> WithReplicas(int replicas)
            => builder.Add(x => x.Replicas = replicas);

        public IObjectBuilder<T> WithRevisionHistory(int revisionHistoryLimit)
            => builder.Add(x => x.RevisionHistoryLimit = revisionHistoryLimit);

        public IObjectBuilder<T> WithSelector(Action<IObjectBuilder<V1LabelSelector>> customize)
        {
            builder.Add(x =>
            {
                x.Selector ??= new V1LabelSelector();
                var selectorBuilder = ObjectBuilder.Create(x.Selector);
                customize(selectorBuilder);
                x.Selector = selectorBuilder.Build();
            });
            return builder;
        }

        public IObjectBuilder<T> WithTemplate(Action<IObjectBuilder<V1PodTemplateSpec>> customize)
        {
            builder.Add(x =>
            {
                x.Template ??= new V1PodTemplateSpec();
                var templateBuilder = ObjectBuilder.Create(x.Template);
                templateBuilder.Add(x => x.Metadata ??= new V1ObjectMeta());
                customize(templateBuilder);
                x.Template = templateBuilder.Build();
            });
            return builder;
        }
    }
}
