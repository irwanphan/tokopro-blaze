using TokoProBlaze.Posting;

namespace TokoProBlaze.Infrastructure;

public sealed record RecalculationStatus(bool Running, bool Paused, int Step, int Total, string Form, string Result, string Error);

/// <summary>Rekalkulasi HPP di latar belakang, dengan Jeda, Lanjut, dan Tutup seperti TokoPro. Hanya satu proses sekaligus.</summary>
public sealed class CostRecalculationJob(string connectionString)
{
    private readonly object gate = new();
    private readonly ManualResetEventSlim resume = new(true);
    private CancellationTokenSource stop = new();
    private RecalculationStatus status = new(false, false, 0, 0, "", "", "");

    public RecalculationStatus Status
    {
        get { lock (gate) return status; }
    }

    public RecalculationStatus Start()
    {
        lock (gate)
        {
            if (status.Running) return status;
            stop = new CancellationTokenSource();
            resume.Set();
            status = new(true, false, 0, 0, "", "", "");
            var token = stop.Token;
            _ = Task.Factory.StartNew(() => Run(token), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            return status;
        }
    }

    public RecalculationStatus Pause()
    {
        lock (gate)
        {
            if (status.Running)
            {
                resume.Reset();
                status = status with { Paused = true };
            }

            return status;
        }
    }

    public RecalculationStatus Resume()
    {
        lock (gate)
        {
            resume.Set();
            status = status with { Paused = false };
            return status;
        }
    }

    public RecalculationStatus Stop()
    {
        lock (gate)
        {
            if (status.Running) stop.Cancel();
            return status;
        }
    }

    private void Run(CancellationToken token)
    {
        try
        {
            var count = new PeriodPoster().RecalculateCost(connectionString, (step, total, form) =>
            {
                lock (gate) status = status with { Step = step, Total = total, Form = form };
                resume.Wait(token);
                token.ThrowIfCancellationRequested();
            });
            Finish($"Rekalkulasi HPP selesai. {count} transaksi dihitung.", "");
        }
        catch (OperationCanceledException)
        {
            Finish("", "Rekalkulasi HPP dihentikan sebelum selesai. Jalankan lagi sampai selesai.");
        }
        catch (Exception ex)
        {
            Finish("", ex.Message);
        }
    }

    private void Finish(string result, string error)
    {
        lock (gate) status = status with { Running = false, Paused = false, Result = result, Error = error };
    }
}
