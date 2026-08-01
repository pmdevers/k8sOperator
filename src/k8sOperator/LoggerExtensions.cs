using Microsoft.Extensions.Logging;

namespace k8s.Operator;

internal static partial class LoggerExtensions
{
    // Reconciler
    [LoggerMessage(
        EventId = 1000,
        Level = LogLevel.Information,
        Message = "Reconciler started.")]
    public static partial void ReconcilerStarted(this ILogger logger);

    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "Reconciler stopped.")]
    public static partial void ReconcilerStopped(this ILogger logger);

    [LoggerMessage(
        EventId = 1002,
        Level = LogLevel.Information,
        Message = "Starting reconciliation for {ResourceType} - {ResourceName}")]
    public static partial void ReconciliationStarting(this ILogger logger, string resourceType, string resourceName);

    [LoggerMessage(
        EventId = 1003,
        Level = LogLevel.Information,
        Message = "Finished reconciliation for {ResourceType} - {ResourceName}")]
    public static partial void ReconciliationFinished(this ILogger logger, string resourceType, string resourceName);

    [LoggerMessage(
        EventId = 1004,
        Level = LogLevel.Error,
        Message = "Error occurred while reconciling {ResourceType} {ResourceName}")]
    public static partial void ReconciliationError(this ILogger logger, Exception exception, string resourceType, string? resourceName);

    // ReconcileResult
    [LoggerMessage(
        EventId = 2000,
        Level = LogLevel.Warning,
        Message = "Skipping patch for {ResourceType}: resource has no name")]
    public static partial void SkippingPatchNoName(this ILogger logger, string resourceType);

    [LoggerMessage(
        EventId = 2001,
        Level = LogLevel.Information,
        Message = "Resource {ResourceType}/{ResourceName} no longer exists, skipping patch")]
    public static partial void SkippingPatchResourceNotFound(this ILogger logger, string resourceType, string resourceName);

    [LoggerMessage(
        EventId = 2002,
        Level = LogLevel.Error,
        Message = "Failed to patch resource {ResourceName}")]
    public static partial void PatchFailed(this ILogger logger, Exception exception, string resourceName);

    // ResourceInformer
    [LoggerMessage(
        EventId = 3000,
        Level = LogLevel.Warning,
        Message = "Deserializer returned null for watch event {EventType} on {ResourceType}")]
    public static partial void DeserializerReturnedNull(this ILogger logger, string eventType, string resourceType);

    [LoggerMessage(
        EventId = 3001,
        Level = LogLevel.Error,
        Message = "Failed to deserialize watch event {EventType} for {ResourceType}. Payload: {Payload}")]
    public static partial void DeserializationFailed(this ILogger logger, Exception exception, string eventType, string resourceType, string payload);

    // OperatorHostedService
    [LoggerMessage(
        EventId = 4000,
        Level = LogLevel.Information,
        Message = "Starting {Operator} - {Version} hosted service - beginning leader election")]
    public static partial void OperatorStarting(this ILogger logger, string @operator, string version);

    [LoggerMessage(
        EventId = 4001,
        Level = LogLevel.Information,
        Message = "Started leading - initializing operator components")]
    public static partial void StartedLeading(this ILogger logger);

    [LoggerMessage(
        EventId = 4002,
        Level = LogLevel.Information,
        Message = "Operator components started successfully")]
    public static partial void OperatorComponentsStarted(this ILogger logger);

    [LoggerMessage(
        EventId = 4003,
        Level = LogLevel.Error,
        Message = "Failed to start operator components")]
    public static partial void OperatorComponentsStartFailed(this ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 4004,
        Level = LogLevel.Information,
        Message = "Stopped leading - shutting down operator components")]
    public static partial void StoppedLeading(this ILogger logger);

    [LoggerMessage(
        EventId = 4005,
        Level = LogLevel.Information,
        Message = "Operator components stopped successfully")]
    public static partial void OperatorComponentsStopped(this ILogger logger);

    [LoggerMessage(
        EventId = 4006,
        Level = LogLevel.Error,
        Message = "Failed to stop operator components")]
    public static partial void OperatorComponentsStopFailed(this ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 4007,
        Level = LogLevel.Information,
        Message = "This instance is now the leader")]
    public static partial void ThisInstanceIsLeader(this ILogger logger);

    [LoggerMessage(
        EventId = 4008,
        Level = LogLevel.Information,
        Message = "New leader elected: {Identity}")]
    public static partial void NewLeaderElected(this ILogger logger, string identity);
}
