using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Services;

/// <summary>Memeriksa jadwal harga semua database terdaftar saat server mulai, lalu tiap menit.</summary>
public sealed class PriceScheduleService(
    DatabaseRegistry registry, PerDatabase<PriceScheduleStore> schedules, ILogger<PriceScheduleService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            foreach (var database in registry.All())
            {
                try
                {
                    var applied = await schedules.For(database).RunDueAsync(stoppingToken);
                    if (applied > 0) logger.LogInformation("{Database}: {Count} jadwal harga diterapkan.", database.Name, applied);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Jadwal harga {Database} gagal diperiksa.", database.Name);
                }
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
