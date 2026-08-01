using k8s.Models;

namespace k8s.Operator.Generation;

public static partial class KubernetesObjectBuilderExtensions
{
    extension<T>(IObjectBuilder<T> builder)
        where T : V1Service
    {
        public IObjectBuilder<T> WithSpec(Action<IObjectBuilder<V1ServiceSpec>> customize)
        {
            builder.Add(x =>
            {
                x.Spec ??= new V1ServiceSpec();
                var specBuilder = ObjectBuilder.Create(x.Spec);
                customize(specBuilder);
                x.Spec = specBuilder.Build();
            });
            return builder;
        }
    }

    extension<T>(IObjectBuilder<T> builder)
        where T : V1ServiceSpec
    {
        public IObjectBuilder<T> WithType(string type)
        {
            builder.Add(x => x.Type = type);
            return builder;
        }
        public IObjectBuilder<T> WithPort(string name, int port, int targetPort, string protocol = "TCP")
        {
            builder.Add(x =>
            {
                x.Ports ??= [];
                x.Ports.Add(new V1ServicePort
                {
                    Name = name,
                    Port = port,
                    TargetPort = targetPort,
                    Protocol = protocol,
                });
            });
            return builder;
        }
        public IObjectBuilder<T> WithSelector(string key, string value)
        {
            builder.Add(x =>
            {
                x.Selector ??= new Dictionary<string, string>();
                x.Selector[key] = value;
            });
            return builder;
        }
    }
}
