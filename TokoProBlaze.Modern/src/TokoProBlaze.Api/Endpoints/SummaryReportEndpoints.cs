using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class SummaryReportEndpoints
{
    public static void MapSummaryReports(this RouteGroupBuilder api)
    {
        api.MapGet("/summary-reports/{kind}", async (string kind, DateTime from, DateTime to, string? gudang, string? barang, string? sn, string? kode,
            LegacyMySqlSummaryReports reports, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await reports.ReportAsync(kind, from, to, gudang ?? "", barang ?? "", sn ?? "", kode ?? "", cancellationToken));
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
    }
}
