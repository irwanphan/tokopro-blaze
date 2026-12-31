using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Akuntansi.Models;

namespace TokoProBlaze.Blazor.Features.Akuntansi.Services;

public sealed class AccountingApiClient(HttpClient httpClient)
{
    private const string Api = "api/accounting";

    public async Task<ClosingStatus> ClosingStatusAsync(int year) =>
        (await httpClient.GetFromJsonAsync<ClosingStatus>($"{Api}/closing?year={year}"))!;

    /// <returns>Pesan kegagalan, atau null kalau berhasil.</returns>
    public Task<string?> CloseAsync(int year, int month) => PostAsync($"{Api}/closing?year={year}&month={month}");

    public Task<string?> CancelClosingAsync(int year, int month) => PostAsync($"{Api}/closing/cancel?year={year}&month={month}");

    public async Task<int> PendingPostingAsync() =>
        (await httpClient.GetFromJsonAsync<PostingCount>($"{Api}/posting"))!.Count;

    public Task<string?> PostNewAsync() => PostAsync($"{Api}/posting");

    private sealed record PostingCount(int Count);

    private async Task<string?> PostAsync(string url)
    {
        var response = await httpClient.PostAsync(url, null);
        if (response.IsSuccessStatusCode) return null;
        return response.StatusCode == System.Net.HttpStatusCode.BadRequest
            ? (await response.Content.ReadFromJsonAsync<ErrorResponse>())?.Message ?? "Permintaan ditolak."
            : $"Server menjawab {(int)response.StatusCode}.";
    }

    private sealed record ErrorResponse(string Message);

    public async Task<List<AccountOption>> AccountsAsync() =>
        await httpClient.GetFromJsonAsync<List<AccountOption>>($"{Api}/accounts") ?? [];

    public async Task<TrialBalance> TrialBalanceAsync(int year, int month) =>
        (await httpClient.GetFromJsonAsync<TrialBalance>($"{Api}/trial-balance?year={year}&month={month}"))!;

    public async Task<BalanceSheet> BalanceSheetAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<BalanceSheet>($"{Api}/balance-sheet?date={date:yyyy-MM-dd}"))!;

    public async Task<PeriodicProfit> PeriodicProfitAsync(DateTime from, DateTime to) =>
        (await httpClient.GetFromJsonAsync<PeriodicProfit>($"{Api}/profit-loss-periodic?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}"))!;

    public async Task<Worksheet> WorksheetAsync(int year, int month) =>
        (await httpClient.GetFromJsonAsync<Worksheet>($"{Api}/worksheet?year={year}&month={month}"))!;

    public async Task<Recap> RecapAsync(DateTime from, DateTime to) =>
        (await httpClient.GetFromJsonAsync<Recap>($"{Api}/recap?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}"))!;

    public async Task<ProfitLoss> ProfitLossAsync(DateTime from, DateTime to) =>
        (await httpClient.GetFromJsonAsync<ProfitLoss>($"{Api}/profit-loss?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}"))!;

    public async Task<CashFlow> CashFlowAsync(DateTime from, DateTime to) =>
        (await httpClient.GetFromJsonAsync<CashFlow>($"{Api}/cash-flow?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}"))!;

    public async Task<EquityChanges> EquityChangesAsync(int year, int month) =>
        (await httpClient.GetFromJsonAsync<EquityChanges>($"{Api}/equity?year={year}&month={month}"))!;

    public async Task<Ledger> LedgerAsync(DateTime from, DateTime to, string first, string last) =>
        (await httpClient.GetFromJsonAsync<Ledger>(
            $"{Api}/ledger?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&first={Uri.EscapeDataString(first)}&last={Uri.EscapeDataString(last)}"))!;
}
