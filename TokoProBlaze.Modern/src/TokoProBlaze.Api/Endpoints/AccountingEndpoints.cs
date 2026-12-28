using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class AccountingEndpoints
{
    private static bool Valid(int year, int month) => year is >= 1900 and <= 2999 && month is >= 0 and <= 12;

    public static void MapAccounting(this RouteGroupBuilder api)
    {
        var accounting = api.MapGroup("/accounting");
        accounting.MapGet("/accounts", async (LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.AccountsAsync(cancellationToken)));
        accounting.MapGet("/trial-balance", async (int year, int month, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Valid(year, month)
                ? Results.Ok(await reports.TrialBalanceAsync(year, month, cancellationToken))
                : Results.BadRequest(new { message = "Periode tidak sah." }));
        accounting.MapGet("/balance-sheet", async (DateTime date, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.BalanceSheetAsync(date, cancellationToken)));
        accounting.MapGet("/profit-loss", async (DateTime from, DateTime to, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.ProfitLossAsync(from, to, cancellationToken)));
        accounting.MapGet("/ledger", async (DateTime from, DateTime to, string first, string last, LegacyMySqlAccountingReports reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.LedgerAsync(from, to, first, last, cancellationToken)));
    }
}
