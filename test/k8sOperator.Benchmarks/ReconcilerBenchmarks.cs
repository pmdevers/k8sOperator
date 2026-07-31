using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using k8s.Models;
using k8s.Operator.Reconciler;
using Microsoft.VSDiagnostics;

namespace k8s.Operator.Benchmarks;
[SimpleJob]
[CPUUsageDiagnoser]
public class ReconcilerBenchmarks
{
    [GlobalSetup]
    public void Setup()
    {
    // Setup not needed for factory methods
    }

    [Benchmark(Description = "ReconcileResult.Success creation")]
    public void CreateSuccessResult()
    {
        var result = ReconcileResult.Success<V1Pod>(x =>
        {
            x.Add(pod =>
            {
                if (pod.Status != null)
                    pod.Status.Phase = "Running";
            });
        });
    }

    [Benchmark(Description = "ReconcileResult.Requeue creation without delay")]
    public void CreateRequeueImmediateResult()
    {
        var result = ReconcileResult.Requeue<V1Pod>(TimeSpan.Zero, builder =>
        {
            builder.Add(pod =>
            {
                if (pod.Status != null)
                    pod.Status.Phase = "Pending";
            });
        });
    }

    [Benchmark(Description = "ReconcileResult.Requeue creation with 30s delay")]
    public void CreateRequeueDelayedResult()
    {
        var result = ReconcileResult.Requeue<V1Pod>(TimeSpan.FromSeconds(30), builder =>
        {
            builder.Add(pod =>
            {
                if (pod.Status != null)
                    pod.Status.Phase = "Pending";
            });
        });
    }

    [Benchmark(Description = "ReconcileResult.Requeue creation without builder")]
    public void CreateRequeueWithoutBuilder()
    {
        var result = ReconcileResult.Requeue<V1Pod>(TimeSpan.FromSeconds(10));
    }

    [Benchmark(Description = "ReconcileResult.Success with metadata update")]
    public void CreateSuccessWithMetadataUpdate()
    {
        var result = ReconcileResult.Success<V1Pod>(x =>
        {
            x.Add(pod =>
            {
                if (pod.Metadata != null)
                    pod.Metadata.Labels = new Dictionary<string, string>
                    {
                        {
                            "processed",
                            "true"
                        },
                        {
                            "timestamp",
                            DateTime.UtcNow.Ticks.ToString()
                        }
                    };
            });
        });
    }

    [Benchmark(Description = "ReconcileResult.Success with spec update")]
    public void CreateSuccessWithSpecUpdate()
    {
        var result = ReconcileResult.Success<V1Pod>(x =>
        {
            x.Add(pod =>
            {
                if (pod.Spec?.Containers != null && pod.Spec.Containers.Count > 0)
                {
                    pod.Spec.Containers[0].ImagePullPolicy = "Always";
                }
            });
        });
    }
}
