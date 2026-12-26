using System.Net;
using TokoProBlaze.Blazor.Features.Keuangan.Models;

namespace TokoProBlaze.Blazor.Features.Keuangan.Services;

public sealed class ReceiptApiClient(HttpClient httpClient)
{
    public async Task<ReceiptOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<ReceiptOptions>("/api/receipts/options"))!;

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberReply>($"/api/receipts/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<List<OpenInvoice>> OpenInvoicesAsync(string customer, DateTime date) =>
        await httpClient.GetFromJsonAsync<List<OpenInvoice>>(
            $"/api/receipts/open-invoices?customer={Uri.EscapeDataString(customer)}&date={date:yyyy-MM-dd}") ?? [];

    /// <returns>Null kalau tersimpan, selain itu alasan penolakannya.</returns>
    public async Task<string?> SaveAsync(ReceiptDraft draft)
    {
        using var response = await httpClient.PostAsJsonAsync("/api/receipts/save", draft);
        if (response.IsSuccessStatusCode) return null;
        return response.StatusCode == HttpStatusCode.BadRequest
            ? (await response.Content.ReadFromJsonAsync<ErrorReply>())?.Message ?? "Pelunasan ditolak."
            : $"Server menjawab {(int)response.StatusCode}. Cek dulu di TokoPro sebelum menyimpan lagi.";
    }

    private sealed record NumberReply(string Number);
    private sealed record ErrorReply(string Message);
}
