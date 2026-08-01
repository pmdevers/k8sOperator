using k8s.Models;

namespace k8s.Operator.Generation;

public static partial class KubernetesObjectBuilderExtensions
{
    extension<T>(IObjectBuilder<T> builder)
        where T : V1PodTemplateSpec
    {
        public IObjectBuilder<T> WithMetadata(Action<IObjectBuilder<V1ObjectMeta>> customize)
        {
            builder.Add(x =>
            {
                x.Metadata ??= new V1ObjectMeta();
                var metadataBuilder = ObjectBuilder.Create(x.Metadata);
                customize(metadataBuilder);
                x.Metadata = metadataBuilder.Build();
            });
            return builder;
        }
        public IObjectBuilder<T> WithSpec(Action<IObjectBuilder<V1PodSpec>> customize)
        {
            builder.Add(x =>
            {
                x.Spec ??= new V1PodSpec();
                var specBuilder = ObjectBuilder.Create(x.Spec);
                customize(specBuilder);
                x.Spec = specBuilder.Build();
            });
            return builder;
        }
    }

    extension<T>(IObjectBuilder<T> builder)
        where T : V1PodSpec
    {
        public IObjectBuilder<T> AddContainer(string name, Action<IObjectBuilder<V1Container>> customize)
        {
            builder.Add(x =>
            {
                x.Containers ??= [];
                var existingContainer = x.Containers.FirstOrDefault(c => c.Name == name);
                var containerBuilder =
                    ObjectBuilder.Create(existingContainer ?? new V1Container())
                        .Add(x => x.Name = name);

                customize(containerBuilder);
                x.Containers = [.. x.Containers.Where(c => c.Name != name), containerBuilder.Build()];
            });
            return builder;
        }

        public IObjectBuilder<T> WithNodeSelector(string key, string value)
        {
            builder.Add(x =>
            {
                x.NodeSelector ??= new Dictionary<string, string>();
                x.NodeSelector[key] = value;
            });
            return builder;
        }

        public IObjectBuilder<T> WithServiceAccountName(string serviceAccountName)
        {
            builder.Add(x => x.ServiceAccountName = serviceAccountName);
            return builder;
        }

        public IObjectBuilder<T> WithSecurityContext(Action<IObjectBuilder<V1PodSecurityContext>> customize)
        {
            builder.Add(x =>
            {
                x.SecurityContext ??= new V1PodSecurityContext();
                var securityContextBuilder = ObjectBuilder.Create(x.SecurityContext);
                customize(securityContextBuilder);
                x.SecurityContext = securityContextBuilder.Build();
            });
            return builder;
        }

        public IObjectBuilder<T> WithContainer(Action<IObjectBuilder<V1Container>> customize)
        {
            builder.Add(x =>
            {
                var containerBuilder = ObjectBuilder.Create(new V1Container());
                customize(containerBuilder);
                x.Containers ??= [];
                x.Containers.Add(containerBuilder.Build());
            });
            return builder;
        }
    }

    extension<T>(IObjectBuilder<T> builder)
        where T : V1Container
    {
        public IObjectBuilder<T> WithImage(string image)
        {
            builder.Add(x => x.Image = image);
            return builder;
        }
        public IObjectBuilder<T> WithPort(int containerPort, string protocol = "TCP")
        {
            builder.Add(x =>
            {
                x.Ports ??= [];
                x.Ports.Add(new V1ContainerPort
                {
                    ContainerPort = containerPort,
                    Protocol = protocol
                });
            });
            return builder;
        }
        public IObjectBuilder<T> WithResources(
            Dictionary<string, ResourceQuantity>? limits = null,
            Dictionary<string, ResourceQuantity>? requests = null)
        {
            builder.Add(x =>
            {
                x.Resources ??= new V1ResourceRequirements();
                x.Resources.Limits = limits;
                x.Resources.Requests = requests;
            });
            return builder;
        }

        public IObjectBuilder<T> AddEnvFromObjectField(string name, string path)
        {
            builder.Add(x =>
            {
                x.Env ??= [];
                x.Env.Add(new()
                {
                    Name = name,
                    ValueFrom = new()
                    {
                        FieldRef = new V1ObjectFieldSelector()
                        {
                            FieldPath = path
                        }
                    }
                });
            });
            return builder;
        }
        public IObjectBuilder<T> AddEnvFromSecretKey(string name, string key, string secretName)
        {
            builder.Add(x =>
            {
                x.Env ??= [];
                x.Env.Add(new()
                {
                    Name = name,
                    ValueFrom = new()
                    {
                        SecretKeyRef = new V1SecretKeySelector()
                        {
                            Key = key,
                            Name = secretName,
                        }
                    }
                });
            });
            return builder;
        }
        public IObjectBuilder<T> AddEnvFromResourceField(string name, string path)
        {
            builder.Add(x =>
            {
                x.Env ??= [];
                x.Env.Add(new()
                {
                    Name = name,
                    ValueFrom = new()
                    {
                        ResourceFieldRef = new V1ResourceFieldSelector
                        {
                            Resource = path
                        }
                    }
                });
            });
            return builder;
        }
        public IObjectBuilder<T> AddEnvFromConfigMapKey(string name, string key, string configMapName)
        {
            builder.Add(x =>
            {
                x.Env ??= [];
                x.Env.Add(new()
                {
                    Name = name,
                    ValueFrom = new()
                    {
                        ConfigMapKeyRef = new V1ConfigMapKeySelector
                        {
                            Key = key,
                            Name = configMapName
                        }
                    }
                });
            });
            return builder;
        }
        public IObjectBuilder<T> WithSecurityContext(Action<IObjectBuilder<V1SecurityContext>> customize)
        {
            builder.Add(x =>
            {
                x.SecurityContext ??= new V1SecurityContext();
                var securityContextBuilder = ObjectBuilder.Create(x.SecurityContext);
                customize(securityContextBuilder);
                x.SecurityContext = securityContextBuilder.Build();
            });
            return builder;
        }
    }

    extension<T>(IObjectBuilder<T> builder)
        where T : V1SecurityContext
    {
        public IObjectBuilder<T> WithAllowPrivilegeEscalation(bool allow = true)
        {
            builder.Add(x => x.AllowPrivilegeEscalation = allow);
            return builder;
        }

        public IObjectBuilder<T> WithRunAsUser(long runAsUser)
        {
            builder.Add(x => x.RunAsUser = runAsUser);
            return builder;
        }
        public IObjectBuilder<T> WithRunAsGroup(long runAsGroup)
        {
            builder.Add(x => x.RunAsGroup = runAsGroup);
            return builder;
        }
        public IObjectBuilder<T> WithRunAsNonRoot(bool runAsNonRoot = true)
        {
            builder.Add(x => x.RunAsNonRoot = runAsNonRoot);
            return builder;
        }

        public IObjectBuilder<T> WithCapabilities(Action<IObjectBuilder<V1Capabilities>> customize)
        {
            builder.Add(x =>
            {
                x.Capabilities ??= new V1Capabilities();
                var capabilitiesBuilder = ObjectBuilder.Create(x.Capabilities);
                customize(capabilitiesBuilder);
                x.Capabilities = capabilitiesBuilder.Build();
            });
            return builder;
        }

        public IObjectBuilder<T> WithSeccompProfile(string type, string? localhostProfile = null)
        {
            builder.Add(x =>
            {
                x.SeccompProfile = new V1SeccompProfile
                {
                    Type = type,
                    LocalhostProfile = localhostProfile
                };
            });
            return builder;
        }
    }

    extension<T>(IObjectBuilder<T> builder)
        where T : V1Capabilities
    {
        public IObjectBuilder<T> Add(string capability)
        {
            builder.Add(x =>
            {
                x.Add ??= [];
                if (!x.Add.Contains(capability))
                {
                    x.Add.Add(capability);
                }
            });
            return builder;
        }
        public IObjectBuilder<T> Drop(string capability)
        {
            builder.Add(x =>
            {
                x.Drop ??= [];
                if (!x.Drop.Contains(capability))
                {
                    x.Drop.Add(capability);
                }
            });
            return builder;
        }
    }

    extension<T>(IObjectBuilder<T> builder)
        where T : V1LabelSelector
    {
        public IObjectBuilder<T> WithMatchLabel(string key, string value)
        {
            builder.Add(x =>
            {
                x.MatchLabels ??= new Dictionary<string, string>();
                x.MatchLabels[key] = value;
            });
            return builder;
        }
    }
}
