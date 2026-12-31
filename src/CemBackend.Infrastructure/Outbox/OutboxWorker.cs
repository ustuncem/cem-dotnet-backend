using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CemBackend.Infrastructure.Outbox;

internal sealed partial class OutboxWorker(OutboxProcessor processor, IOptions<OutboxOptions> options,
    ILogger<OutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.IntervalInSeconds));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await processor.ProcessBatchAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                LogBatchFailure(logger, exception);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox polling failed. Will retry on the next tick.")]
    private static partial void LogBatchFailure(ILogger logger, Exception exception);
}
