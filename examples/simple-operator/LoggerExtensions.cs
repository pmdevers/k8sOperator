using Microsoft.Extensions.Logging;

namespace simple_operator;

internal static partial class LoggerExtensions
{
    [LoggerMessage(
        EventId = 1000,
        Level = LogLevel.Information,
        Message = "Reconciling MyApp {Name} in namespace {Namespace}")]
    public static partial void ReconcilingMyApp(this ILogger logger, string name, string? @namespace);

    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "Total apps in cache: {Count}")]
    public static partial void TotalAppsInCache(this ILogger logger, int count);
}
