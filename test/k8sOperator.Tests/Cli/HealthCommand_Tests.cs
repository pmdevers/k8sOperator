using k8s;
using k8s.Models;
using k8s.Operator.Cli.Commands;
using k8s.Operator.Configuration;
using k8sOperator.Tests.TestKube;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace k8sOperator.Tests.Cli;

public class HealthCommand_Tests
{
    [Test]
    public async Task Should_return_error_when_kubernetes_connection_is_not_available()
    {
        var options = new OperatorOptions
        {
            Name = "demo-operator",
            Namespace = "default"
        };

        var host = CreateHost(options, kubernetes: null);
        var command = new HealthCommand(host);

        using var writer = new StringWriter();
        var exitCode = await command.ExecuteAsync([], writer);
        var output = writer.ToString();

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(output).Contains("Kubernetes connection is not available.");
    }

    [Test]
    public async Task Should_return_success_when_no_custom_resources_are_configured()
    {
        using var server = new TestKubeApiServer();

        var options = new OperatorOptions
        {
            Name = "demo-operator",
            Namespace = "default"
        };

        var host = CreateHost(options, server.Client);
        var command = new HealthCommand(host);

        using var writer = new StringWriter();
        var exitCode = await command.ExecuteAsync([], writer);
        var output = writer.ToString();

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(output).Contains("No custom resources are configured.");
    }

    [Test]
    public async Task Should_report_ok_for_available_custom_resource()
    {
        using var server = new TestKubeApiServer(api =>
        {
            api.CustomObjects.WatchListClusterCustomObjectAsync<TestResource>();
        });

        var options = new OperatorOptions
        {
            Name = "demo-operator",
            Namespace = "default"
        };
        options.Install.Resources.Add(typeof(TestResource));

        var host = CreateHost(options, server.Client);
        var command = new HealthCommand(host);

        using var writer = new StringWriter();
        var exitCode = await command.ExecuteAsync([], writer);
        var output = writer.ToString();

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(output).Contains("OK TestResource (testresources.tests.k8s.io/v1)");
    }

    private static IHost CreateHost(OperatorOptions options, IKubernetes? kubernetes)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddSingleton(options);

        if (kubernetes is not null)
        {
            builder.Services.AddSingleton(kubernetes);
        }

        return builder.Build();
    }

    [KubernetesEntity(Group = "tests.k8s.io", ApiVersion = "v1", Kind = "TestResource", PluralName = "testresources")]
    private sealed class TestResource : IKubernetesObject<V1ObjectMeta>
    {
        public string ApiVersion { get; set; } = "tests.k8s.io/v1";
        public string Kind { get; set; } = "TestResource";
        public V1ObjectMeta Metadata { get; set; } = new();
    }
}
