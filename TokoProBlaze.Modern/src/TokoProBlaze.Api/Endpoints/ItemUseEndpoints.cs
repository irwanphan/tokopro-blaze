using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class ItemUseEndpoints
{
    private static ItemUseDraft Clean(ItemUseDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        KodeGudang = draft.KodeGudang ?? "",
        KodeAkun = draft.KodeAkun?.Trim(),
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = (draft.Items ?? []).Select(i => i with
        {
            KodeBarang = i.KodeBarang ?? "", Satuan = i.Satuan ?? "", Catatan = i.Catatan?.Trim() ?? "", KodeAset = i.KodeAset ?? "",
        }).ToList(),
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

    public static void MapItemUses(this RouteGroupBuilder api)
    {
        var uses = api.MapGroup("/item-uses");
        uses.MapGet("", async (DateTime from, DateTime to, LegacyMySqlItemUseWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        uses.MapGet("/detail", async (DateTime from, DateTime to, LegacyMySqlItemUseWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.DetailAsync(from, to, cancellationToken)));
        uses.MapGet("/next-number", async (DateTime date, LegacyMySqlItemUseWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        uses.MapGet("/choices", async (LegacyMySqlItemUseWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ChoicesAsync(cancellationToken)));
        uses.MapGet("/item", (string no, LegacyMySqlItemUseWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        uses.MapPost("/save", (ItemUseDraft draft, HttpContext http, LegacyMySqlItemUseWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        uses.MapPost("/update", (ItemUseDraft draft, int versi, HttpContext http, LegacyMySqlItemUseWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        uses.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlItemUseWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}
