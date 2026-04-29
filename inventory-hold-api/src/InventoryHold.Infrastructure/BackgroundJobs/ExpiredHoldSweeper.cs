using InventoryHold.Domain.Configuration;
using InventoryHold.Domain.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InventoryHold.Infrastructure.BackgroundJobs;

public sealed class ExpiredHoldSweeper : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<ExpiredHoldSweeper> _logger;
    private readonly TimeSpan _interval;

    public ExpiredHoldSweeper(
        IServiceProvider services,
        IOptions<HoldOptions> options,
        ILogger<ExpiredHoldSweeper> logger)
    {
        _services = services;
        _logger = logger;
        _interval = TimeSpan.FromSeconds(Math.Max(5, options.Value.SweeperIntervalSeconds));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ExpiredHoldSweeper started; interval = {Interval}", _interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _services.CreateScope();
                var holdService = scope.ServiceProvider.GetRequiredService<IHoldService>();
                var swept = await holdService.SweepExpiredAsync(stoppingToken);
                if (swept > 0)
                    _logger.LogInformation("Sweeper expired {Count} hold(s)", swept);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ExpiredHoldSweeper iteration failed");
            }

            try { await Task.Delay(_interval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
