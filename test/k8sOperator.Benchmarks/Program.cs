using BenchmarkDotNet.Running;

namespace k8s.Operator.Benchmarks;

internal class Program
{
    static void Main(string[] args)
    {
        var summary = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
