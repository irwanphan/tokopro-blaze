using System.Net;
using TokoProBlaze.Blazor.Features.Pembelian.Models;

namespace TokoProBlaze.Blazor.Features.Pembelian.Services;

public sealed class PurchaseReturnApiClient(HttpClient httpClient)
{
    private const string Root = "/api/purchase-returns";

    public async Task<PurchaseReturnOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<PurchaseReturnOptions>($"{Root}/options"))!;

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberReply>($"{Root}/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<List<ReturnableInvoice>> InvoicesAsync(string supplier, DateTime date) =>
        await httpClient.GetFromJsonAsync<List<ReturnableInvoice>>(
            $"{Root}/invoices?supplier={Uri.EscapeDataString(supplier)}&date={date:yyyy-MM-dd}") ?? [];

    public async Task<List<PurchaseReturnRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<PurchaseReturnRow>>($"{Root}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<(ReturnableDetail? Detail, string? Error)> InvoiceAsync(string noFaktur)
    {
        using var response = await httpClient.GetAsync($"{Root}/invoice?no={Uri.EscapeDataString(noFaktur)}");
        return response.IsSuccessStatusCode
            ? (await response.Content.ReadFromJsonAsync<ReturnableDetail>(), null)
            : (null, await ErrorAsync(response));
    }

    public async Task<(StoredPurchaseReturn? Stored, string? Error)> LoadAsync(string noForm)
    {
        using var response = await httpClient.GetAsync($"{Root}/item?no={Uri.EscapeDataString(noForm)}");
        return response.IsSuccessStatusCode
            ? (await response.Content.ReadFromJsonAsync<StoredPurchaseReturn>(), null)
            : (null, await ErrorAsync(response));
    }

    public async Task<(PurchaseReturnTotals? Totals, string? Error)> PreviewAsync(PurchaseReturnDraft draft, string? versi)
    {
        using var response = await httpClient.PostAsJsonAsync(
            versi is null ? $"{Root}/preview" : $"{Root}/preview?versi={Uri.EscapeDataString(versi)}", draft);
        return response.IsSuccessStatusCode
            ? (await response.Content.ReadFromJsonAsync<PurchaseReturnTotals>(), null)
            : (null, await ErrorAsync(response));
    }

    /// <returns>Null kalau tersimpan, selain itu alasan penolakannya.</returns>
    public async Task<string?> SaveAsync(PurchaseReturnDraft draft, string? versi)
    {
        using var response = await httpClient.PostAsJsonAsync(
            versi is null ? $"{Root}/save" : $"{Root}/update?versi={Uri.EscapeDataString(versi)}", draft);
        return response.IsSuccessStatusCode ? null : await ErrorAsync(response);
    }

    public async Task<string?> DeleteAsync(string noForm, string versi)
    {
        using var response = await httpClient.PostAsync($"{Root}/delete?no={Uri.EscapeDataString(noForm)}&versi={Uri.EscapeDataString(versi)}", null);
        return response.IsSuccessStatusCode ? null : await ErrorAsync(response);
    }

    private static async Task<string> ErrorAsync(HttpResponseMessage response) =>
        response.StatusCode == HttpStatusCode.BadRequest
            ? (await response.Content.ReadFromJsonAsync<ErrorReply>())?.Message ?? "Retur ditolak."
            : $"Server menjawab {(int)response.StatusCode}. Cek dulu daftar retur sebelum mengulang.";

    private sealed record NumberReply(string Number);
    private sealed record ErrorReply(string Message);
}
