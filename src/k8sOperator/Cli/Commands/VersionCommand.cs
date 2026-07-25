using k8s.Operator.Configuration;
using Microsoft.Extensions.Options;

namespace k8s.Operator.Cli.Commands;

[OperatorCommand("version", "Display version information", 0, "-v", "--version")]
public class VersionCommand(IOptions<OperatorOptions> options) : IOperatorCommand
{
    private readonly OperatorOptions config = options.Value;
    public Task<int> ExecuteAsync(string[] args, TextWriter writer)
    {
        writer.WriteLine($"{config.Name} v{config.Version}");
        writer.WriteLine($"{config.Container.FullImage()}");
        return Task.FromResult(0);
    }
}

