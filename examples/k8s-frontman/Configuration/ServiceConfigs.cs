using k8s.Frontman.Configuration;
using k8s.Frontman.Domain.Providers;
using k8s.Frontman.Domain.Releases;
using k8s.Operator;

namespace Provisioner.Configuration;

public static class ServiceConfigs
{
    public static WebApplicationBuilder AddServiceConfigs(this WebApplicationBuilder builder, ILogger logger)
    {
        builder.Services.AddResponseCaching();
        builder.Services.AddResponseCompression();

        builder.Services.AddOperator(x =>
        {
            x.WithDeployment();
            x.WithService();

            x.Install.Resources.Add(typeof(V1Provider));
            x.Install.Resources.Add(typeof(V1Release));
        });

        logger.LogInformation("Registered service configuration.");

        return builder;
    }
}
