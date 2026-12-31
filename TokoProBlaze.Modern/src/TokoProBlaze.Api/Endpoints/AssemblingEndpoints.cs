using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class AssemblingEndpoints
{
    private static AssemblingDraft Clean(AssemblingDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        KodeGudang = draft.KodeGudang ?? "",
        KodeAkun = draft.KodeAkun?.Trim(),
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

    public static void MapAssemblings(this RouteGroupBuilder api)
    {
        var assemblings = api.MapGroup("/assemblings");
        assemblings.MapGet("", async (DateTime from, DateTime to, LegacyMySqlAssemblingWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        assemblings.MapGet("/options", async (LegacyMySqlSalesLookup sales, LegacyMySqlExchangeWriter accounts,
            LegacyMySqlItemWarehouse warehouses, LegacyMySqlExpiry expiry, CancellationToken cancellationToken) =>
        {
            var options = await sales.OptionsAsync(cancellationToken);
            return Results.Ok(new
            {
                options.Warehouses,
                options.Warehouse,
                Accounts = await accounts.AccountsAsync(cancellationToken),
                PerItem = await warehouses.EnabledAsync(cancellationToken),
                Expiry = await expiry.EnabledAsync(cancellationToken),
            });
        });
        assemblings.MapGet("/items", async (string? q, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok((await lookup.ItemsAsync(q ?? "", "", cancellationToken))
                .Select(i => new { i.Kode, i.Nama, i.Satuan, Units = i.Units.Select(u => u.Satuan) })));
        assemblings.MapGet("/item-units", async (string codes, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok((await lookup.ItemsByCodeAsync([.. codes.Split('|', StringSplitOptions.RemoveEmptyEntries)], "", cancellationToken))
                .Select(i => new { i.Kode, i.Nama, i.Satuan, Units = i.Units.Select(u => u.Satuan) })));
        assemblings.MapGet("/next-number", async (DateTime date, LegacyMySqlAssemblingWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        assemblings.MapGet("/item", (string no, LegacyMySqlAssemblingWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        assemblings.MapPost("/preview", (AssemblingDraft draft, int? versi, LegacyMySqlAssemblingWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.PreviewAsync(Clean(draft), versi, cancellationToken)));
        assemblings.MapPost("/save", (AssemblingDraft draft, HttpContext http, LegacyMySqlAssemblingWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken)));
        assemblings.MapPost("/update", (AssemblingDraft draft, int versi, HttpContext http, LegacyMySqlAssemblingWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken)));
        assemblings.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlAssemblingWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}
