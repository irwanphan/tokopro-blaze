using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class OpeningInvoiceEndpoints
{
    public static void MapOpeningInvoices(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/opening-invoices/{kind:regex(^(piutang|hutang)$)}");
        group.MapGet("", async (string kind, string? pihak, LegacyMySqlOpeningInvoiceWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(kind == "hutang", pihak ?? "", cancellationToken)));
        group.MapPost("", (string kind, string pihak, string? asal, OpeningInvoiceDraft draft, HttpContext http,
                LegacyMySqlOpeningInvoiceWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.SaveAsync(kind == "hutang", pihak, draft, asal ?? "", http.UserId(), "BLAZE-WEB", cancellationToken)));
        group.MapDelete("", (string kind, string pihak, string faktur, HttpContext http,
                LegacyMySqlOpeningInvoiceWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.DeleteAsync(kind == "hutang", pihak, faktur, http.UserId(), "BLAZE-WEB", cancellationToken)));
    }

    private static async Task<IResult> Guarded(Func<Task> action)
    {
        try
        {
            await action();
            return Results.NoContent();
        }
        catch (PurchaseRejectedException ex)
        {
            return Results.BadRequest(new { message = ex.Message });
        }
    }
}
