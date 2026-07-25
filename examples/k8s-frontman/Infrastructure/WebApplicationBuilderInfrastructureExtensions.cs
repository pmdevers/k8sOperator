using k8s.Frontman.Features.Providers;
using k8s.Frontman.Features.Releases;
using Microsoft.Extensions.Logging;

namespace Provisioner.Infrastructure;

public static class WebApplicationBuilderInfrastructureExtensions
{
    public static WebApplicationBuilder AddInfrastructure(this WebApplicationBuilder builder, ILogger logger)
    {
        logger.LogInformation("Infrastructure registration completed.");
        return builder;
    }

    public static WebApplication UseAppMiddleware(this WebApplication app)
    {
        app.UseResponseCaching();
        app.UseResponseCompression();

        app.MapProvider();
        app.MapRelease();

        return app;
    }
}
