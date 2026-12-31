using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class AccountingEndpoints
{
    private static bool Valid(int year, int month) => year is >= 1900 and <= 2999 && month is >= 0 and <= 12;

    public static void MapAccounting(this RouteGroupBuilder api)
    {
        var accounting = api.MapGroup("/accounting");
        accounting.MapGet("/closing", async (int year, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Valid(year, 0)
                ? Results.Ok(await reports.ClosingStatusAsync(year, cancellationToken))
                : Results.BadRequest(new { message = "Tahun tidak sah." }));
        accounting.MapPost("/closing", async (int year, int month, HttpContext http, LegacyMySqlClosingWriter writer, CancellationToken cancellationToken) =>
        {
            if (!Valid(year, month) || month == 0) return Results.BadRequest(new { message = "Periode tidak sah." });
            try
            {
                await writer.CloseAsync(year, month, http.UserId(), "BLAZE-WEB", cancellationToken);
                return Results.Ok(new { year, month });
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
        accounting.MapPost("/closing/cancel", async (int year, int month, HttpContext http, LegacyMySqlClosingWriter writer, CancellationToken cancellationToken) =>
        {
            if (!Valid(year, month) || month == 0) return Results.BadRequest(new { message = "Periode tidak sah." });
            try
            {
                await writer.CancelAsync(year, month, http.UserId(), "BLAZE-WEB", cancellationToken);
                return Results.Ok(new { year, month });
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
        accounting.MapGet("/posting", async (LegacyMySqlClosingWriter writer, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(new { count = await writer.CountNewAsync(cancellationToken) });
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
        accounting.MapPost("/posting", async (HttpContext http, LegacyMySqlClosingWriter writer, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(new { count = await writer.PostNewAsync(http.UserId(), "BLAZE-WEB", cancellationToken) });
            }
            catch (PurchaseRejectedException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        });
        accounting.MapGet("/accounts", async (LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.AccountsAsync(cancellationToken)));
        accounting.MapGet("/trial-balance", async (int year, int month, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Valid(year, month)
                ? Results.Ok(await reports.TrialBalanceAsync(year, month, cancellationToken))
                : Results.BadRequest(new { message = "Periode tidak sah." }));
        accounting.MapGet("/balance-sheet", async (DateTime date, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.BalanceSheetAsync(date, cancellationToken)));
        accounting.MapGet("/profit-loss-periodic", async (DateTime from, DateTime to, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.PeriodicProfitAsync(from, to, cancellationToken)));
        accounting.MapGet("/worksheet", async (int year, int month, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.WorksheetAsync(year, month, cancellationToken)));
        accounting.MapGet("/recap", async (DateTime from, DateTime to, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.RecapAsync(from, to, cancellationToken)));
        accounting.MapGet("/profit-loss", async (DateTime from, DateTime to, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.ProfitLossAsync(from, to, cancellationToken)));
        accounting.MapGet("/cash-flow", async (DateTime from, DateTime to, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.CashFlowAsync(from, to, cancellationToken)));
        accounting.MapGet("/equity", async (int year, int month, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            year is >= 1900 and <= 9998 && month is >= 0 and <= 12
                ? Results.Ok(await reports.EquityChangesAsync(year, month, cancellationToken))
                : Results.BadRequest(new { message = "Periode tidak valid." }));
        accounting.MapGet("/ledger", async (DateTime from, DateTime to, string first, string last, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.LedgerAsync(from, to, first, last, cancellationToken)));
    }
}
