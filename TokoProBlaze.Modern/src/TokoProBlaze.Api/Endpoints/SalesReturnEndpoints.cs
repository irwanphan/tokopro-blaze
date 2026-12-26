using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class SalesReturnEndpoints
{
    public static void MapSalesReturns(this RouteGroupBuilder api)
    {
        var returns = api.MapGroup("/sales-returns");
        returns.MapGet("/options", async (LegacyMySqlSalesReturnWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OptionsAsync(cancellationToken)));
        returns.MapGet("/next-number", async (DateTime date, LegacyMySqlSalesReturnWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        returns.MapGet("/invoices", async (string customer, DateTime date, LegacyMySqlSalesReturnWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.InvoicesAsync(customer, date, cancellationToken)));
        returns.MapGet("/invoice", (string no, LegacyMySqlSalesReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.InvoiceAsync(no, cancellationToken)));
        returns.MapGet("", async (DateTime from, DateTime to, LegacyMySqlSalesReturnWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        returns.MapGet("/item", (string no, LegacyMySqlSalesReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.LoadAsync(no, cancellationToken)));
        returns.MapPost("/preview", (SalesReturnDraft draft, string? versi, HttpContext http, LegacyMySqlSalesReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.PreviewAsync(Clean(draft), http.UserId(), versi, cancellationToken)));
        returns.MapPost("/save", (SalesReturnDraft draft, HttpContext http, LegacyMySqlSalesReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken)));
        returns.MapPost("/update", (SalesReturnDraft draft, string versi, HttpContext http, LegacyMySqlSalesReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken)));
        returns.MapPost("/delete", (string no, string versi, HttpContext http, LegacyMySqlSalesReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { no };
            }));
    }

    private static SalesReturnDraft Clean(SalesReturnDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        Diskon = draft.Diskon?.Trim() ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = draft.Items ?? [],
    };

    private static async Task<IResult> Guarded<T>(Func<Task<T>> action)
    {
        try
        {
            return Results.Ok(await action());
        }
        catch (PurchaseRejectedException ex)
        {
            return Results.BadRequest(new { message = ex.Message });
        }
    }
}
