using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class TransferEndpoints
{
    private static TransferDraft Clean(TransferDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        GudangDari = draft.GudangDari ?? "",
        GudangTuju = draft.GudangTuju ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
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

    public static void MapTransfers(this RouteGroupBuilder api)
    {
        var transfers = api.MapGroup("/transfers");
        transfers.MapGet("", async (DateTime from, DateTime to, LegacyMySqlTransferWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        transfers.MapGet("/options", async (LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
        {
            var options = await lookup.OptionsAsync(cancellationToken);
            return Results.Ok(new { options.Warehouses, options.Warehouse });
        });
        transfers.MapGet("/items", async (string? q, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok((await lookup.ItemsAsync(q ?? "", "", cancellationToken))
                .Select(i => new { i.Kode, i.Nama, i.Satuan, Units = i.Units.Select(u => u.Satuan) })));
        transfers.MapGet("/item-units", async (string codes, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok((await lookup.ItemsByCodeAsync([.. codes.Split('|', StringSplitOptions.RemoveEmptyEntries)], "", cancellationToken))
                .Select(i => new { i.Kode, i.Nama, i.Satuan, Units = i.Units.Select(u => u.Satuan) })));
        transfers.MapGet("/stock", async (string code, LegacyMySqlTransferWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.StockAsync(code, cancellationToken)));
        transfers.MapGet("/next-number", async (DateTime date, LegacyMySqlTransferWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        transfers.MapGet("/item", (string no, LegacyMySqlTransferWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        transfers.MapPost("/save", (TransferDraft draft, HttpContext http, LegacyMySqlTransferWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        transfers.MapPost("/update", (TransferDraft draft, int versi, HttpContext http, LegacyMySqlTransferWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        transfers.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlTransferWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}
