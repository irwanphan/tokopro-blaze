using System.Text.Json;
using Microsoft.JSInterop;

namespace TokoProBlaze.Blazor.Features.Pengaturan.Services;

/// <summary>Bila API menolak karena Periode Transaksi, tanya user lalu kirim ulang, seperti "Lanjutkan?" di desktop.</summary>
public sealed class PeriodConfirmHandler(IJSRuntime js) : DelegatingHandler
{
    private sealed record ErrorResponse(string Message);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Content is not null) await request.Content.LoadIntoBufferAsync(cancellationToken);
        var response = await base.SendAsync(request, cancellationToken);
        if (!response.Headers.Contains("X-Periode-Ditolak")) return response;

        // Dibaca sebagai byte supaya isi jawaban masih bisa dibaca lagi oleh klien pemanggil.
        var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var message = JsonSerializer.Deserialize<ErrorResponse>(body, JsonSerializerOptions.Web)?.Message;
        bool proceed;
        try
        {
            proceed = await js.InvokeAsync<bool>("tokoConfirm", TimeSpan.FromMinutes(4), $"{message} Lanjutkan?");
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            return response;
        }
        if (!proceed) return response;

        var retry = new HttpRequestMessage(request.Method, request.RequestUri) { Content = request.Content };
        foreach (var header in request.Headers) retry.Headers.TryAddWithoutValidation(header.Key, header.Value);
        retry.Headers.Add("X-Lanjut-Periode", "1");
        response.Dispose();
        return await base.SendAsync(retry, cancellationToken);
    }
}
