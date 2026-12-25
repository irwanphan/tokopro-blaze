using TokoProBlaze.Blazor.Models.Reports;

namespace TokoProBlaze.Blazor.Services.Reports;

public sealed class SalesInvoiceApiClient(HttpClient httpClient)
{
    public async Task<List<SalesInvoiceSummary>> SearchAsync(string keyword) =>
        await httpClient.GetFromJsonAsync<List<SalesInvoiceSummary>>($"/api/sales-invoices?q={Uri.EscapeDataString(keyword)}") ?? [];

    public async Task<ReportData> GetAsync(string noForm)
    {
        var data = await httpClient.GetFromJsonAsync<ReportData>($"/api/sales-invoices/detail?noForm={Uri.EscapeDataString(noForm)}")
            ?? throw new HttpRequestException("Faktur kosong.");
        // Nama kolom MySQL tidak selalu sama huruf besar-kecilnya dengan tag di layout.
        var header = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var field in FakturJualSample.Fields)
        {
            var match = data.Header.FirstOrDefault(p => p.Key.Equals(field.Tag, StringComparison.OrdinalIgnoreCase));
            if (match.Key is not null) header[field.Tag] = match.Value;
        }
        foreach (var (key, value) in data.Header) header.TryAdd(key, value);

        var items = data.Items.Select(item =>
        {
            var row = new Dictionary<string, string>(item, StringComparer.Ordinal);
            foreach (var field in FakturJualSample.Fields.Where(f => f.PerItem))
            {
                var match = item.FirstOrDefault(p => p.Key.Equals(field.Tag, StringComparison.OrdinalIgnoreCase));
                if (match.Key is not null) row[field.Tag] = match.Value;
            }
            return row;
        }).ToList();
        return new ReportData(header, items);
    }
}
