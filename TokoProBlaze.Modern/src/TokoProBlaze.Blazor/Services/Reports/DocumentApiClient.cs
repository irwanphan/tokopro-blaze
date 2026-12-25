using TokoProBlaze.Blazor.Models.Reports;

namespace TokoProBlaze.Blazor.Services.Reports;

public sealed class DocumentApiClient(HttpClient httpClient)
{
    public async Task<List<DocumentSummary>> SearchAsync(ReportDefinition definition, string keyword) =>
        await httpClient.GetFromJsonAsync<List<DocumentSummary>>($"/api/documents/{definition.Id}?q={Uri.EscapeDataString(keyword)}") ?? [];

    public async Task<List<PurchaseInvoiceRow>> ListPurchasesAsync(DateTime from, DateTime to) =>
        await httpClient.GetFromJsonAsync<List<PurchaseInvoiceRow>>($"/api/purchase-invoices?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}") ?? [];

    public async Task<ReportData> GetAsync(ReportDefinition definition, string noForm)
    {
        var data = await httpClient.GetFromJsonAsync<ReportData>($"/api/documents/{definition.Id}/detail?noForm={Uri.EscapeDataString(noForm)}")
            ?? throw new HttpRequestException("Dokumen kosong.");
        // Nama kolom MySQL tidak selalu sama huruf besar-kecilnya dengan tag di layout.
        var header = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var field in definition.Fields)
        {
            var match = data.Header.FirstOrDefault(p => p.Key.Equals(field.Tag, StringComparison.OrdinalIgnoreCase));
            if (match.Key is not null) header[field.Tag] = match.Value;
        }
        foreach (var (key, value) in data.Header) header.TryAdd(key, value);

        var items = data.Items.Select(item =>
        {
            var row = new Dictionary<string, string>(item, StringComparer.Ordinal);
            foreach (var field in definition.Fields.Where(f => f.PerItem))
            {
                var match = item.FirstOrDefault(p => p.Key.Equals(field.Tag, StringComparison.OrdinalIgnoreCase));
                if (match.Key is not null) row[field.Tag] = match.Value;
            }
            return row;
        }).ToList();
        return new ReportData(header, items);
    }
}
