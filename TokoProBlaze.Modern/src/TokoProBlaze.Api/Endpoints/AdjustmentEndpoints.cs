using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class AdjustmentEndpoints
{
    private static AdjustmentDraft Clean(AdjustmentDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        KodeGudang = draft.KodeGudang ?? "",
        KodeAkun = draft.KodeAkun?.Trim(),
        Catatan = draft.Catatan?.Trim() ?? "",
        NoOpname = draft.NoOpname?.Trim() ?? "",
        Items = (draft.Items ?? []).Select(i => i with { KodeBarang = i.KodeBarang ?? "", Satuan = i.Satuan ?? "", Catatan = i.Catatan?.Trim() ?? "" }).ToList(),
    };

    private static async Task<IResult> Guarded(Func<Task<object>> action)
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

    public static void MapAdjustments(this RouteGroupBuilder api)
    {
        var adjustments = api.MapGroup("/adjustments");
        adjustments.MapGet("", async (DateTime from, DateTime to, LegacyMySqlAdjustmentWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        adjustments.MapGet("/options", async (LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
        {
            var options = await lookup.OptionsAsync(cancellationToken);
            return Results.Ok(new { options.Warehouses, options.Warehouse });
        });
        adjustments.MapGet("/items", async (string? q, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok((await lookup.ItemsAsync(q ?? "", "", cancellationToken))
                .Select(i => new { i.Kode, i.Nama, i.Satuan, Units = i.Units.Select(u => u.Satuan) })));
        adjustments.MapGet("/item-units", async (string codes, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok((await lookup.ItemsByCodeAsync([.. codes.Split('|', StringSplitOptions.RemoveEmptyEntries)], "", cancellationToken))
                .Select(i => new { i.Kode, i.Nama, i.Satuan, Units = i.Units.Select(u => u.Satuan) })));
        adjustments.MapGet("/accounts", async (LegacyMySqlAdjustmentWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.AccountsAsync(cancellationToken)));
        adjustments.MapGet("/stock", async (string code, LegacyMySqlTransferWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.StockAsync(code, cancellationToken)));
        adjustments.MapGet("/next-number", async (DateTime date, LegacyMySqlAdjustmentWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        adjustments.MapGet("/item", (string no, LegacyMySqlAdjustmentWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        adjustments.MapPost("/save", (AdjustmentDraft draft, HttpContext http, LegacyMySqlAdjustmentWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        adjustments.MapPost("/update", (AdjustmentDraft draft, int versi, HttpContext http, LegacyMySqlAdjustmentWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        adjustments.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlAdjustmentWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}
