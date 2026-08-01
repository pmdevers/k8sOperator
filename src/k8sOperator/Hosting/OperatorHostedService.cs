using k8s.LeaderElection;
using k8s.LeaderElection.ResourceLock;
using k8s.Operator.Configuration;
using k8s.Operator.Informer;
using k8s.Operator.Reconciler;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace k8s.Operator.Hosting;

public class OperatorHostedService : IHostedService
{
    private readonly ILogger<OperatorHostedService> _logger;
    private readonly SharedInformerFactory _informerFactory;
    private readonly ReconcilerFactory _reconcilerFactory;
    private readonly LeaderElector _leaderElector;
    private readonly OperatorOptions _configuration;
    private Task? _leaderElectionTask;
    private CancellationTokenSource _leaderElectionCts = new();

    public OperatorHostedService(
        IKubernetes client,
        ILogger<OperatorHostedService> logger,
        SharedInformerFactory informerFactory,
        ReconcilerFactory reconcilerFactory,
        IOptions<OperatorOptions> config)
    {
        _logger = logger;
        _informerFactory = informerFactory;
        _reconcilerFactory = reconcilerFactory;
        _configuration = config.Value;

        var leaseLock = new LeaseLock(
            client: client,
            @namespace: _configuration.Namespace,
            name: _configuration.Lease.LeaseName ?? $"{_configuration.Name}-leader-election",
            identity: Environment.MachineName
        );

        var leaderElectionConfig = new LeaderElectionConfig(leaseLock)
        {
            LeaseDuration = _configuration.Lease.LeaseDuration,
            RenewDeadline = _configuration.Lease.RenewDeadline,
            RetryPeriod = _configuration.Lease.RetryPeriod
        };

        _leaderElector = new LeaderElector(leaderElectionConfig);
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.OperatorStarting(_configuration.Name, _configuration.Version);

        _leaderElector.OnStartedLeading += OnStartedLeading;
        _leaderElector.OnStoppedLeading += OnStoppedLeading;
        _leaderElector.OnNewLeader += OnNewLeader;

        _leaderElectionCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _leaderElectionTask = _leaderElector.RunAndTryToHoldLeadershipForeverAsync(_leaderElectionCts.Token);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _leaderElectionCts.CancelAsync();

        if (_leaderElectionTask != null)
        {
            try
            {
                await _leaderElectionTask;
            }
            catch (OperationCanceledException)
            {
                // gracefull shutdown
            }
        }

        _leaderElectionCts.Dispose();
    }

    private void OnStartedLeading()
    {
        _logger.StartedLeading();

        Task.Run(async () =>
        {
            try
            {
                var token = _leaderElectionCts?.Token ?? CancellationToken.None;
                await _informerFactory.StartAsync(token);
                await _informerFactory.WaitForCacheSyncAsync(token);
                await _reconcilerFactory.StartAsync(token);
                _logger.OperatorComponentsStarted();
            }
            catch (Exception ex)
            {
                _logger.OperatorComponentsStartFailed(ex);
                _leaderElectionCts?.Cancel();
            }
        }, _leaderElectionCts.Token);
    }

    private void OnStoppedLeading()
    {
        _logger.StoppedLeading();

        Task.Run(async () =>
        {
            try
            {
                await _reconcilerFactory.StopAsync(CancellationToken.None);
                await _informerFactory.StopAsync(CancellationToken.None);
                _logger.OperatorComponentsStopped();
            }
            catch (Exception ex)
            {
                _logger.OperatorComponentsStopFailed(ex);
            }
        }, _leaderElectionCts.Token);
    }

    private void OnNewLeader(string identity)
    {
        if (identity == Environment.MachineName)
        {
            _logger.ThisInstanceIsLeader();
        }
        else
        {
            _logger.NewLeaderElected(identity);
        }
    }
}
