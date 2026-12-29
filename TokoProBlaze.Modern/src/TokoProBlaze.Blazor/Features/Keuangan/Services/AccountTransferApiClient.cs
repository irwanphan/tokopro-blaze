using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Keuangan.Models;

namespace TokoProBlaze.Blazor.Features.Keuangan.Services;

public sealed class AccountTransferApiClient(HttpClient httpClient)
{
    private const string Api = "/api/account-transfers";
    private sealed record NumberResponse(string Number);
    private sealed record ErrorResponse(string Message);
    private sealed record Written(string NoForm);

    public async Task<List<AccountTransferRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<AccountTransferRow>>($"{Api}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<AccountTransferAccounts> AccountsAsync() =>
        (await httpClient.GetFromJsonAsync<AccountTransferAccounts>($"{Api}/accounts"))!;

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberResponse>($"{Api}/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<(StoredAccountTransfer? Transfer, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredAccountTransfer>(await httpClient.GetAsync($"{Api}/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<string?> SaveAsync(AccountTransferDraft draft, int? versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsJsonAsync(versi is null ? $"{Api}/save" : $"{Api}/update?versi={versi}", draft))).Error;

    public async Task<string?> DeleteAsync(string noForm, int versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsync($"{Api}/delete?no={Uri.EscapeDataString(noForm)}&versi={versi}", null))).Error;

    private static async Task<(T? Value, string? Error)> ReadAsync<T>(HttpResponseMessage response) where T : class
    {
        using (response)
        {
            if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<T>(), null);
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                return (null, (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak.");
            }

            return (null, $"Server menjawab {(int)response.StatusCode}.");
        }
    }
}
