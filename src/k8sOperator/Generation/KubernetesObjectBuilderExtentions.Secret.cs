using k8s.Models;

namespace k8s.Operator.Generation;

public static partial class KubernetesObjectBuilderExtensions
{
    extension<T>(IObjectBuilder<T> builder)
        where T : V1Secret
    {
        public IObjectBuilder<T> WithStringData(string key, string value)
        {
            builder.Add(x =>
            {
                x.StringData ??= new Dictionary<string, string>();
                x.StringData[key] = value;
            });
            return builder;
        }
        public IObjectBuilder<T> WithStringData(IDictionary<string, string> data)
        {
            builder.Add(x =>
            {
                x.StringData ??= new Dictionary<string, string>();
                foreach (var kvp in data)
                {
                    x.StringData[kvp.Key] = kvp.Value;
                }
            });
            return builder;
        }
        public IObjectBuilder<T> WithData(string key, byte[] value)
        {
            builder.Add(x =>
            {
                x.Data ??= new Dictionary<string, byte[]>();
                x.Data[key] = value;
            });
            return builder;
        }
        public IObjectBuilder<T> WithSecretType(string type)
        {
            builder.Add(x =>
            {
                x.Type = type;
            });
            return builder;
        }
    }
}
