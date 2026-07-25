using simple_operator.Features.Applications;
using simple_operator.Features.Todos;
using System.Text.Json.Serialization;

namespace simple_operator;

[JsonSerializable(typeof(V1MyApp))]
[JsonSerializable(typeof(V1MyAppSpec))]
[JsonSerializable(typeof(V1MyAppStatus))]
[JsonSerializable(typeof(V1TodoItem))]
[JsonSerializable(typeof(V1TodoSpec))]
[JsonSerializable(typeof(V1TodoStatus))]
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = false,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    GenerationMode = JsonSourceGenerationMode.Default)]
public partial class AppJsonSerializerContext : JsonSerializerContext
{
}
