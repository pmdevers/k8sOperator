using k8s.Autorest;
using k8s.Models;
using k8s.Operator.Configuration;
using k8s.Operator.Generation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net;
using System.Reflection;

namespace k8s.Operator.Cli.Commands;

[OperatorCommand("health", "Checks whether the operator custom resources are available in Kubernetes.", 0, "-H", "--health")]
public class HealthCommand(IHost app) : IOperatorCommand
{
    public async Task<int> ExecuteAsync(string[] args, TextWriter writer)
    {

        var kubernetes = app.Services.GetService<IKubernetes>();
        if (kubernetes is null)
        {
            await writer.WriteLineAsync("Kubernetes connection is not available.");
            return 1;
        }

        var config = app.Services.GetRequiredService<OperatorOptions>();
        var resources = config.Install.Resources
            .Select(resourceType => new
            {
                Entity = resourceType.GetCustomAttribute<KubernetesEntityAttribute>(),
                Scope = resourceType.GetCustomAttribute<EntityScopeAttribute>() ?? EntityScopeAttribute.Default
            })
            .Where(resource => resource.Entity is not null)
            .ToList();

        if (resources.Count == 0)
        {
            await writer.WriteLineAsync("No custom resources are configured.");
            return 0;
        }

        var namespaceName = config.Namespace ?? "default";
        var allAvailable = true;

        foreach (var resource in resources)
        {
            var entity = resource.Entity!;

            try
            {
                if (string.Equals(resource.Scope.Scope, nameof(EntityScope.Namespaced), StringComparison.OrdinalIgnoreCase))
                {
                    await kubernetes.CustomObjects.ListNamespacedCustomObjectAsync<KubernetesObject>(
                        group: entity.Group,
                        version: entity.ApiVersion,
                        plural: entity.PluralName,
                        namespaceParameter: namespaceName,
                        cancellationToken: CancellationToken.None);
                }
                else
                {
                    await kubernetes.CustomObjects.ListClusterCustomObjectAsync<KubernetesObject>(
                        group: entity.Group,
                        version: entity.ApiVersion,
                        plural: entity.PluralName,
                        cancellationToken: CancellationToken.None);
                }

                await writer.WriteLineAsync($"OK {entity.Kind} ({entity.PluralName}.{entity.Group}/{entity.ApiVersion})");
            }
            catch (HttpOperationException ex) when (ex.Response is { StatusCode: HttpStatusCode.NotFound })
            {
                allAvailable = false;
                await writer.WriteLineAsync($"Missing {entity.Kind} ({entity.PluralName}.{entity.Group}/{entity.ApiVersion})");
            }
            catch (Exception ex)
            {
                allAvailable = false;
                await writer.WriteLineAsync($"Failed {entity.Kind} ({entity.PluralName}.{entity.Group}/{entity.ApiVersion}): {ex.Message}");
            }
        }

        return allAvailable ? 0 : 1;
    }
}
