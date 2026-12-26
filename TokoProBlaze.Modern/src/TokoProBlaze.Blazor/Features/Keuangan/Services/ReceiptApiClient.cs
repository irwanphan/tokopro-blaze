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

    public async Task<List<ReceiptRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<ReceiptRow>>($"/api/receipts?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<(StoredReceipt? Receipt, string? Error)> LoadAsync(string noForm)
    {
        using var response = await httpClient.GetAsync($"/api/receipts/item?no={Uri.EscapeDataString(noForm)}");
        return response.IsSuccessStatusCode
            ? (await response.Content.ReadFromJsonAsync<StoredReceipt>(), null)
            : (null, await ErrorAsync(response));
    }

    /// <returns>Null kalau tersimpan, selain itu alasan penolakannya.</returns>
    public async Task<string?> SaveAsync(ReceiptDraft draft, int? versi, string? password)
    {
        using var response = await httpClient.PostAsJsonAsync(versi is null ? "/api/receipts/save" : $"/api/receipts/update?versi={versi}", new { Draft = draft, Password = password });
        return response.IsSuccessStatusCode ? null : await ErrorAsync(response);
    }

    public async Task<string?> DeleteAsync(string noForm, int versi)
    {
        using var response = await httpClient.PostAsync($"/api/receipts/delete?no={Uri.EscapeDataString(noForm)}&versi={versi}", null);
        return response.IsSuccessStatusCode ? null : await ErrorAsync(response);
    }

    private static async Task<string> ErrorAsync(HttpResponseMessage response) =>
        response.StatusCode == HttpStatusCode.BadRequest
            ? (await response.Content.ReadFromJsonAsync<ErrorReply>())?.Message ?? "Pelunasan ditolak."
            : $"Server menjawab {(int)response.StatusCode}. Cek dulu daftar pelunasan sebelum mengulang.";

    private sealed record NumberReply(string Number);
    private sealed record ErrorReply(string Message);
}
