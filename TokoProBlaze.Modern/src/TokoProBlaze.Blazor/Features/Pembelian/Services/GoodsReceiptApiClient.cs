using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Pembelian.Models;

namespace TokoProBlaze.Blazor.Features.Pembelian.Services;

public sealed class GoodsReceiptApiClient(HttpClient httpClient)
{
    private const string Base = "/api/goods-receipts";

    private sealed record NumberResponse(string Number);
    private sealed record ErrorResponse(string Message);
    private sealed record Written(string NoForm);

    public async Task<List<GoodsReceiptRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<GoodsReceiptRow>>($"{Base}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<GoodsReceiptOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<GoodsReceiptOptions>($"{Base}/options"))!;

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberResponse>($"{Base}/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<List<GoodsReceiptOrderLine>> InvoiceLinesAsync(string supplier, string noForm) =>
        await httpClient.GetFromJsonAsync<List<GoodsReceiptOrderLine>>(
            $"{Base}/invoice-lines?supplier={Uri.EscapeDataString(supplier)}&no={Uri.EscapeDataString(noForm)}") ?? [];

    public async Task<List<GoodsReceiptOrderLine>> OpenLinesAsync(string supplier, string noForm) =>
        await httpClient.GetFromJsonAsync<List<GoodsReceiptOrderLine>>(
            $"{Base}/open-lines?supplier={Uri.EscapeDataString(supplier)}&no={Uri.EscapeDataString(noForm)}") ?? [];

    public async Task<IEnumerable<GoodsReceiptItemOption>> ItemsAsync(string? search, CancellationToken cancellationToken) =>
        await httpClient.GetFromJsonAsync<List<GoodsReceiptItemOption>>($"{Base}/items?q={Uri.EscapeDataString(search ?? "")}", cancellationToken) ?? [];

    public async Task<List<GoodsReceiptItemOption>> ItemUnitsAsync(IEnumerable<string> codes) =>
        await httpClient.GetFromJsonAsync<List<GoodsReceiptItemOption>>($"{Base}/item-units?codes={Uri.EscapeDataString(string.Join('|', codes))}") ?? [];

    public async Task<(StoredGoodsReceipt? Receipt, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredGoodsReceipt>(await httpClient.GetAsync($"{Base}/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<string?> SaveAsync(GoodsReceiptDraft draft, int? versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsJsonAsync(
            versi is null ? $"{Base}/save" : $"{Base}/update?versi={versi}", draft))).Error;

    public async Task<string?> DeleteAsync(string noForm, int versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsync($"{Base}/delete?no={Uri.EscapeDataString(noForm)}&versi={versi}", null))).Error;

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
