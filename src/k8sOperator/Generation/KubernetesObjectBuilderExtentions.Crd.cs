using k8s.Models;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace k8s.Operator.Generation;

public static partial class KubernetesObjectBuilderExtensions
{
    extension<T>(IObjectBuilder<T> builder)
        where T : V1CustomResourceDefinition
    {
        public IObjectBuilder<T> WithSpec(Action<IObjectBuilder<V1CustomResourceDefinitionSpec>> customize)
        {
            builder.Add(x =>
            {
                x.Spec ??= new V1CustomResourceDefinitionSpec();
                var specBuilder = ObjectBuilder.Create(x.Spec);
                customize(specBuilder);
                x.Spec = specBuilder.Build();
            });
            return builder;
        }
    }

    extension<T>(IObjectBuilder<T> builder)
        where T : V1CustomResourceDefinitionSpec
    {
        public IObjectBuilder<T> WithGroup(string group)
        {
            builder.Add(x =>
            {
                x.Group = group;
            });
            return builder;
        }
        public IObjectBuilder<T> WithNames(string kind, string kindList, string plural, string singular)
        {
            builder.Add(x =>
            {
                x.Names = new V1CustomResourceDefinitionNames
                {
                    Kind = kind,
                    ListKind = kindList,
                    Plural = plural,
                    Singular = singular
                };
            });
            return builder;
        }
        public IObjectBuilder<T> WithScope(string scope)
        {
            builder.Add(x =>
            {
                x.Scope = scope;
            });
            return builder;
        }
        public IObjectBuilder<T> WithVersion(string version, Action<IObjectBuilder<V1CustomResourceDefinitionVersion>>? customize = null)
        {
            builder.Add(x =>
            {
                var versionBuilder = ObjectBuilder.Create(new V1CustomResourceDefinitionVersion());
                versionBuilder.Add(v => v.Name = version);
                customize?.Invoke(versionBuilder);
                x.Versions ??= [];
                x.Versions.Add(versionBuilder.Build());
            });
            return builder;
        }
    }

    extension<T>(IObjectBuilder<T> builder)
        where T : V1CustomResourceDefinitionVersion
    {
        public IObjectBuilder<T> WithSchemaForType(Type type)
        {
            builder.Add(x =>
            {
                var schemaBuilder = ObjectBuilder.Create(x.Schema ?? new());
                schemaBuilder.ForType(type);
                x.Schema = schemaBuilder.Build();
            });
            return builder;
        }

        public IObjectBuilder<T> WithSubResources()
        {
            builder.Add(x =>
            {
                x.Subresources = new V1CustomResourceSubresources
                {
                    Status = new(),
                };
            });
            return builder;
        }

        public IObjectBuilder<T> WithServed(bool served)
        {
            builder.Add(x => x.Served = served);
            return builder;
        }

        public IObjectBuilder<T> WithStorage(bool storage)
        {
            builder.Add(x => x.Storage = storage);
            return builder;
        }

        public IObjectBuilder<T> WithAdditionalPrinterColumn(string name, string type, string description, string jsonPath)
        {
            builder.Add(x =>
            {
                x.AdditionalPrinterColumns ??= [];
                x.AdditionalPrinterColumns.Add(new V1CustomResourceColumnDefinition
                {
                    Name = name,
                    Type = type,
                    Description = description,
                    JsonPath = jsonPath
                });
            });
            return builder;
        }
    }

    extension<T>(IObjectBuilder<T> builder)
        where T : V1CustomResourceValidation
    {
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)]
        public IObjectBuilder<T> ForType(Type type)
        {
            var s = ObjectBuilder.Create<V1JSONSchemaProps>();

            s.OfType("object");

            var status = type.GetProperty("Status")?.PropertyType;
            var spec = type.GetProperty("Spec")?.PropertyType;

            if (status is not null)
            {
                s.WithProperty("status", sub =>
                {
                    sub.ObjectType(status);
                });
            }

            if (spec is not null)
            {
                s.WithProperty("spec", sub =>
                {
                    sub.ObjectType(spec);
                });
            }

            builder.Add(x =>
            {
                x.OpenAPIV3Schema = s.Build();
            });
            return builder;
        }
    }

    extension<T>(IObjectBuilder<T> builder)
        where T : V1JSONSchemaProps
    {
        public IObjectBuilder<T> WithProperty(string name, Action<IObjectBuilder<V1JSONSchemaProps>> customize)
        {
            builder.Add(x =>
            {
                var propBuilder = ObjectBuilder.Create(new V1JSONSchemaProps());
                customize(propBuilder);
                x.Properties ??= new Dictionary<string, V1JSONSchemaProps>();
                x.Properties[$"{name[..1].ToLowerInvariant()}{name[1..]}"] = propBuilder.Build();
            });
            return builder;
        }

        public IObjectBuilder<T> OfType(string type)
        {
            builder.Add(x =>
            {
                x.Type = type;
            });
            return builder;
        }

        public IObjectBuilder<T> OfType(Type type, bool nullable = false, string? pattern = null, object? defaultValue = null)
        {
            if (type == typeof(string))
            {
                builder.Add(x =>
                {
                    x.Type = "string";
                    x.Nullable = nullable;

                    if (pattern is not null)
                        x.Pattern = pattern;

                    if (defaultValue is not null)
                        x.DefaultProperty = defaultValue;
                });
                return builder;
            }
            else if (type == typeof(int) || type == typeof(long) || type == typeof(short))
            {
                builder.Add(x =>
                {
                    x.Type = "integer";
                    x.Nullable = nullable;
                });
                return builder;
            }
            else if (type == typeof(float) || type == typeof(double) || type == typeof(decimal))
            {
                builder.Add(x =>
                {
                    x.Type = "number";
                    x.Nullable = nullable;
                });
                return builder;
            }
            else if (type == typeof(bool))
            {
                builder.Add(x =>
                {
                    x.Type = "boolean";
                    x.Nullable = nullable;
                });
                return builder;
            }
            if (type == typeof(DateTime))
            {
                builder.Add(x =>
                {
                    x.Type = "string";
                    x.Nullable = nullable;
                });
                return builder;
            }

            if (type.Name == typeof(Nullable<>).Name && type.GenericTypeArguments.Length == 1)
            {
                return builder.OfType(type.GenericTypeArguments[0], true);
            }

            if (type.IsArray)
            {
                var elementType = type.GetElementType()!;
                var itemSchema = ObjectBuilder.Create<V1JSONSchemaProps>();
                itemSchema.OfType(elementType);

                builder.Add(x =>
                {
                    x.Type = "array";
                    x.Items = itemSchema.Build();
                    x.Nullable = nullable;
                });
                return builder;
            }

            if (type.IsGenericType &&
            (type.GetGenericTypeDefinition() == typeof(List<>) ||
             type.GetGenericTypeDefinition() == typeof(IList<>) ||
             type.GetGenericTypeDefinition() == typeof(ICollection<>) ||
             type.GetGenericTypeDefinition() == typeof(IEnumerable<>)))
            {
                var elementType = type.GetGenericArguments()[0];
                var itemSchema = ObjectBuilder.Create<V1JSONSchemaProps>()
                    .OfType(elementType);

                builder.Add(x =>
                {
                    x.Type = "array";
                    x.Items = itemSchema.Build();
                    x.Nullable = nullable;
                });
                return builder;
            }

            return type.BaseType?.FullName switch
            {
                "System.Object" => builder.ObjectType(type),
                //"System.ValueType" => context.MapValueType(type),
                "System.Enum" => builder.EnumType(type),
                _ => throw new InvalidOperationException($"Invalid type: '{type}'."),
            };
        }

        private IObjectBuilder<T> ObjectType(Type type)
        {
            switch (type.FullName)
            {
                case "k8s.Models.V1ObjectMeta":
                    builder.Add(x =>
                    {
                        x.Type = "object";
                        x.Nullable = false;
                    });
                    return builder;
                case "k8s.Models.IntstrIntOrString":
                    builder.Add(x =>
                    {
                        x.XKubernetesIntOrString = true;
                        x.Nullable = false;
                    });
                    return builder;

                default:
                    if (typeof(IKubernetesObject).IsAssignableFrom(type) &&
                        type is { IsAbstract: false, IsInterface: false })
                    {
                        builder.Add(x =>
                        {
                            x.Type = "object";
                            x.Properties = null;
                            x.XKubernetesPreserveUnknownFields = true;
                            x.XKubernetesEmbeddedResource = true;
                            x.Nullable = false;
                        });
                        return builder;
                    }

                    builder.OfType("object");
                    builder.IsNullable(false);
                    foreach (var prop in type.GetProperties())
                    {
                        var pattern = prop.GetCustomAttribute<PatternAttribute>();
                        var defaultValue = prop.GetCustomAttribute<DefaultAttribute>();

                        builder.WithProperty(prop.Name, s => s.OfType(prop.PropertyType, prop.PropertyType.IsNullable(), pattern?.Pattern, defaultValue?.Default));
                    }

                    builder.WithRequired(type.GetProperties()
                        .Where(x => !x.PropertyType.IsNullable())
                        .Select(x => x.Name).ToList() switch
                    {
                        { Count: > 0 } p => p,
                        _ => null,
                    });

                    return builder;
            }
        }

        public IObjectBuilder<T> WithRequired(IEnumerable<string>? names)
        {
            builder.Add(x => x.Required = names?.Select(name => $"{name[..1].ToLowerInvariant()}{name[1..]}").ToList());
            return builder;
        }

        public IObjectBuilder<T> IsNullable(bool nullable)
        {
            builder.Add(x => x.Nullable = nullable);
            return builder;
        }

        public IObjectBuilder<T> EnumType(Type type)
        {
            if (!type.IsEnum)
                throw new InvalidOperationException($"Type '{type}' is not an enum.");

            builder.Add(x =>
            {
                x.Type = "string";
                x.EnumProperty = [.. Enum.GetNames(type).Cast<object>()];
            });
            return builder;
        }
    }
}
