using k8s.Models;

namespace k8s.Operator.Generation;

public static partial class KubernetesObjectBuilderExtensions
{
    extension<T>(IObjectBuilder<T> builder)
        where T : V1ConfigMap
    {
        public IObjectBuilder<T> WithData(string key, string value)
        {
            builder.Add(x =>
            {
                x.Data ??= new Dictionary<string, string>();
                x.Data[key] = value;
            });
            return builder;
        }
        public IObjectBuilder<T> WithData(IDictionary<string, string> data)
        {
            builder.Add(x =>
            {
                x.Data ??= new Dictionary<string, string>();
                foreach (var kvp in data)
                {
                    x.Data[kvp.Key] = kvp.Value;
                }
            });
            return builder;
        }
        public IObjectBuilder<T> WithBinaryData(string key, byte[] value)
        {
            builder.Add(x =>
            {
                x.BinaryData ??= new Dictionary<string, byte[]>();
                x.BinaryData[key] = value;
            });
            return builder;
        }
        public IObjectBuilder<T> WithImmutable(bool immutable = true)
        {
            builder.Add(x =>
            {
                x.Immutable = immutable;
            });
            return builder;
        }
    }
}
