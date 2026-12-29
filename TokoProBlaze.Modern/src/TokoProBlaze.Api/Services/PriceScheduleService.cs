using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Services;

/// <summary>Memeriksa jadwal harga saat server mulai, lalu tiap menit.</summary>
public sealed class PriceScheduleService(PriceScheduleStore schedules, ILogger<PriceScheduleService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                var applied = await schedules.RunDueAsync(stoppingToken);
                if (applied > 0) logger.LogInformation("{Count} jadwal harga diterapkan.", applied);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Jadwal harga gagal diperiksa.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
