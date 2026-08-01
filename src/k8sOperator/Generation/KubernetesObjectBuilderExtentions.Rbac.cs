using k8s.Models;

namespace k8s.Operator.Generation;

public static partial class KubernetesObjectBuilderExtensions
{
    extension<T>(IObjectBuilder<T> builder)
        where T : V1ClusterRoleBinding
    {
        public IObjectBuilder<T> WithRoleRef(string apiGroup, string kind, string name)
        {
            builder.Add(x =>
            {
                x.RoleRef = new()
                {
                    ApiGroup = apiGroup,
                    Kind = kind,
                    Name = name
                };
            });
            return builder;
        }

        public IObjectBuilder<T> WithSubject(string kind, string name, string? apiGroup = null, string? ns = null)
        {
            builder.Add(x =>
            {
                x.Subjects ??= [];
                x.Subjects.Add(new()
                {
                    ApiGroup = apiGroup,
                    Kind = kind,
                    Name = name,
                    NamespaceProperty = ns
                });
            });
            return builder;
        }
    }

    extension<T>(IObjectBuilder<T> builder)
        where T : V1ClusterRole
    {
        public IObjectBuilder<T> AddRule(Action<IObjectBuilder<V1PolicyRule>> customize)
        {
            builder.Add(x =>
            {
                var ruleBuilder = ObjectBuilder.Create(new V1PolicyRule());
                customize(ruleBuilder);
                x.Rules ??= [];
                x.Rules.Add(ruleBuilder.Build());
            });
            return builder;
        }
    }

    extension<T>(IObjectBuilder<T> builder)
        where T : V1PolicyRule
    {
        public IObjectBuilder<T> WithApiGroups(string[] apiGroups)
        {
            builder.Add(x =>
            {
                x.ApiGroups = apiGroups;
            });
            return builder;
        }
        public IObjectBuilder<T> WithResources(string[] resources)
        {
            builder.Add(x =>
            {
                x.Resources = resources;
            });
            return builder;
        }
        public IObjectBuilder<T> WithVerbs(string[] verbs)
        {
            builder.Add(x =>
            {
                x.Verbs = verbs;
            });
            return builder;
        }
    }
}
