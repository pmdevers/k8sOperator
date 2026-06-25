using k8s.Operator.Cli.Helpers;

namespace k8s.Operator.Cli;

public class RootCommand(CommandRegistry registry) : IOperatorCommand
{
    public async Task<int> ExecuteAsync(string[] args, TextWriter writer)
    {
        var commandName = args.Length > 0 ? args[0] : "help";
        var command = registry.Get(commandName);

        if (command == null)
        {
            await writer.WriteLineAsync($"Unknown command: {commandName}");
            await writer.WriteLineAsync();

            return 1;
        }

        // Parse command-specific options and arguments
        var commandArgs = args.Skip(1).ToArray();
        CommandArgumentParser.Parse(command, commandArgs);

        return await command.ExecuteAsync(commandArgs, writer);
    }
}
