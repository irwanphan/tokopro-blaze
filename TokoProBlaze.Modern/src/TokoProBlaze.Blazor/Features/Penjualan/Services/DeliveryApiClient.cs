using System.Net.Http.Json;
using TokoProBlaze.Blazor.Features.Penjualan.Models;

namespace TokoProBlaze.Blazor.Features.Penjualan.Services;

public sealed class DeliveryApiClient(HttpClient httpClient)
{
    private const string Base = "/api/deliveries";

    private sealed record NumberResponse(string Number);
    private sealed record ErrorResponse(string Message);
    private sealed record Written(string NoForm);

    public async Task<List<DeliveryRow>> ListAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<DeliveryRow>>($"{Base}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<DeliveryOptions> OptionsAsync() =>
        (await httpClient.GetFromJsonAsync<DeliveryOptions>($"{Base}/options"))!;

    public async Task<string> NextNumberAsync(DateTime date) =>
        (await httpClient.GetFromJsonAsync<NumberResponse>($"{Base}/next-number?date={date:yyyy-MM-dd}"))!.Number;

    public async Task<List<DeliveryOrderLine>> OpenLinesAsync(string customer, string noForm) =>
        await httpClient.GetFromJsonAsync<List<DeliveryOrderLine>>(
            $"{Base}/open-lines?customer={Uri.EscapeDataString(customer)}&no={Uri.EscapeDataString(noForm)}") ?? [];

    public async Task<List<DeliveryOrderLine>> InvoiceLinesAsync(string customer, string noForm) =>
        await httpClient.GetFromJsonAsync<List<DeliveryOrderLine>>(
            $"{Base}/invoice-lines?customer={Uri.EscapeDataString(customer)}&no={Uri.EscapeDataString(noForm)}") ?? [];

    public async Task<IEnumerable<DeliveryItemOption>> ItemsAsync(string? search, CancellationToken cancellationToken) =>
        await httpClient.GetFromJsonAsync<List<DeliveryItemOption>>($"{Base}/items?q={Uri.EscapeDataString(search ?? "")}", cancellationToken) ?? [];

    public async Task<List<DeliveryItemOption>> ItemUnitsAsync(IEnumerable<string> codes) =>
        await httpClient.GetFromJsonAsync<List<DeliveryItemOption>>($"{Base}/item-units?codes={Uri.EscapeDataString(string.Join('|', codes))}") ?? [];

    public async Task<(StoredDelivery? Delivery, string? Error)> LoadAsync(string noForm) =>
        await ReadAsync<StoredDelivery>(await httpClient.GetAsync($"{Base}/item?no={Uri.EscapeDataString(noForm)}"));

    public async Task<string?> SaveAsync(DeliveryDraft draft, string? password, int? versi) =>
        (await ReadAsync<Written>(await httpClient.PostAsJsonAsync(
            versi is null ? $"{Base}/save" : $"{Base}/update?versi={versi}", new { draft, password }))).Error;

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
