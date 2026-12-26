using System.Net;
using TokoProBlaze.Blazor.Features.Keuangan.Models;

namespace TokoProBlaze.Blazor.Features.Keuangan.Services;

public sealed class PaymentApiClient(HttpClient httpClient)
{
    public async Task<PaymentOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<PaymentOptions>("/api/payments/options"))!;

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberReply>($"/api/payments/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<List<OpenBill>> OpenBillsAsync(string supplier, DateTime date) =>
        await httpClient.GetFromJsonAsync<List<OpenBill>>(
            $"/api/payments/open-bills?supplier={Uri.EscapeDataString(supplier)}&date={date:yyyy-MM-dd}") ?? [];

    public async Task<List<PaymentRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<PaymentRow>>($"/api/payments?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<(StoredPayment? Payment, string? Error)> LoadAsync(string noForm)
    {
        using var response = await httpClient.GetAsync($"/api/payments/item?no={Uri.EscapeDataString(noForm)}");
        return response.IsSuccessStatusCode
            ? (await response.Content.ReadFromJsonAsync<StoredPayment>(), null)
            : (null, await ErrorAsync(response));
    }

    /// <returns>Null kalau tersimpan, selain itu alasan penolakannya.</returns>
    public async Task<string?> SaveAsync(PaymentDraft draft, int? versi, string? password)
    {
        using var response = await httpClient.PostAsJsonAsync(versi is null ? "/api/payments/save" : $"/api/payments/update?versi={versi}", new { Draft = draft, Password = password });
        return response.IsSuccessStatusCode ? null : await ErrorAsync(response);
    }

    public async Task<string?> DeleteAsync(string noForm, int versi)
    {
        using var response = await httpClient.PostAsync($"/api/payments/delete?no={Uri.EscapeDataString(noForm)}&versi={versi}", null);
        return response.IsSuccessStatusCode ? null : await ErrorAsync(response);
    }

    private static async Task<string> ErrorAsync(HttpResponseMessage response) =>
        response.StatusCode == HttpStatusCode.BadRequest
            ? (await response.Content.ReadFromJsonAsync<ErrorReply>())?.Message ?? "Pelunasan ditolak."
            : $"Server menjawab {(int)response.StatusCode}. Cek dulu daftar pelunasan sebelum mengulang.";

    private sealed record NumberReply(string Number);
    private sealed record ErrorReply(string Message);
}
