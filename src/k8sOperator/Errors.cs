using k8s.Operator.Cli;

namespace k8s.Operator;

internal static class Errors
{
    // Configuration
    public static ArgumentException InvalidKubernetesName(string displayName, string paramName) =>
        new($"{displayName} must be a valid Kubernetes name: lowercase alphanumeric characters, '-' or '.', " +
            "must start and end with an alphanumeric character, and be 63 characters or less.",
            paramName);

    // Cli
    public static ArgumentException MissingOperatorCommandAttribute() =>
        new($"Command type must have {nameof(OperatorCommandAttribute)}");

    public static InvalidOperationException CommandMissingOperatorCommandAttribute() =>
        new("Command does not have an OperatorCommandAttribute");

    public static InvalidOperationException RequiredOptionMissing(string name) =>
        new($"Required option '{name}' is missing.");

    public static InvalidOperationException RequiredArgumentMissing(string name) =>
        new($"Required argument '{name}' is missing.");

    // Informer
    public static InvalidOperationException MissingKubernetesEntityAttribute(string typeName) =>
        new($"Type {typeName} must have KubernetesEntityAttribute");

    // Reconciler
    public static InvalidOperationException DuplicateReconcilerRegistration(string typeFullName) =>
        new($"A reconciler for '{typeFullName}' has already been registered. " +
            $"Each resource type can only have one reconciler.");

    public static InvalidOperationException UnexpectedReconcileContextType(string expectedType, string actualType) =>
        new($"Expected {expectedType} but got {actualType}.");

    public static InvalidOperationException MissingKubernetesEntityAttributeOnReconcileTarget(string typeName) =>
        new($"Missing {nameof(k8s.Models.KubernetesEntityAttribute)} on {typeName}");

    public static InvalidCastException CannotCastResource(string fromType, string toType) =>
        new($"Cannot cast resource {fromType} to {toType}.");

    // Generation
    public static InvalidOperationException UnsupportedSchemaType(string typeName) =>
        new($"Invalid type: '{typeName}'.");

    public static InvalidOperationException TypeIsNotEnum(string typeName) =>
        new($"Type '{typeName}' is not an enum.");
}
