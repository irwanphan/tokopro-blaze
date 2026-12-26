using System.Net;
using TokoProBlaze.Blazor.Features.Pembelian.Models;
using TokoProBlaze.Blazor.Features.Penjualan.Models;

namespace TokoProBlaze.Blazor.Features.Penjualan.Services;

public sealed class SalesReturnApiClient(HttpClient httpClient)
{
    private const string Root = "/api/sales-returns";

    public async Task<SalesReturnOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<SalesReturnOptions>($"{Root}/options"))!;

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberReply>($"{Root}/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<List<ReturnableInvoice>> InvoicesAsync(string customer, DateTime date) =>
        await httpClient.GetFromJsonAsync<List<ReturnableInvoice>>(
            $"{Root}/invoices?customer={Uri.EscapeDataString(customer)}&date={date:yyyy-MM-dd}") ?? [];

    public async Task<List<SalesReturnRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<SalesReturnRow>>($"{Root}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<(SalesReturnDetail? Detail, string? Error)> InvoiceAsync(string noFaktur)
    {
        using var response = await httpClient.GetAsync($"{Root}/invoice?no={Uri.EscapeDataString(noFaktur)}");
        return response.IsSuccessStatusCode
            ? (await response.Content.ReadFromJsonAsync<SalesReturnDetail>(), null)
            : (null, await ErrorAsync(response));
    }

    public async Task<(StoredSalesReturn? Stored, string? Error)> LoadAsync(string noForm)
    {
        using var response = await httpClient.GetAsync($"{Root}/item?no={Uri.EscapeDataString(noForm)}");
        return response.IsSuccessStatusCode
            ? (await response.Content.ReadFromJsonAsync<StoredSalesReturn>(), null)
            : (null, await ErrorAsync(response));
    }

    public async Task<(SalesReturnTotals? Totals, string? Error)> PreviewAsync(SalesReturnDraft draft, string? versi)
    {
        using var response = await httpClient.PostAsJsonAsync(
            versi is null ? $"{Root}/preview" : $"{Root}/preview?versi={Uri.EscapeDataString(versi)}", draft);
        return response.IsSuccessStatusCode
            ? (await response.Content.ReadFromJsonAsync<SalesReturnTotals>(), null)
            : (null, await ErrorAsync(response));
    }

    /// <returns>Null kalau tersimpan, selain itu alasan penolakannya.</returns>
    public async Task<string?> SaveAsync(SalesReturnDraft draft, string? versi)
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
