using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class OpnameEndpoints
{
    private static OpnameDraft Clean(OpnameDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        KodeGudang = draft.KodeGudang ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = (draft.Items ?? []).Select(i => i with { KodeBarang = i.KodeBarang ?? "", Catatan = i.Catatan?.Trim() ?? "", Catatan2 = i.Catatan2?.Trim() ?? "" }).ToList(),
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

    public static void MapOpnames(this RouteGroupBuilder api)
    {
        var opnames = api.MapGroup("/opnames");
        opnames.MapGet("", async (DateTime from, DateTime to, LegacyMySqlOpnameWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        opnames.MapGet("/detail", async (DateTime from, DateTime to, LegacyMySqlOpnameWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.DetailAsync(from, to, cancellationToken)));
        opnames.MapGet("/next-number", async (DateTime date, LegacyMySqlOpnameWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        opnames.MapGet("/item-info", (string code, LegacyMySqlOpnameWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.ItemAsync(code, cancellationToken)));
        opnames.MapGet("/item", (string no, LegacyMySqlOpnameWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        opnames.MapGet("/adjustment-draft", (string no, LegacyMySqlOpnameWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.AdjustmentDraftAsync(no, cancellationToken)));
        opnames.MapPost("/save", (OpnameDraft draft, HttpContext http, LegacyMySqlOpnameWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        opnames.MapPost("/update", (OpnameDraft draft, int versi, HttpContext http, LegacyMySqlOpnameWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        opnames.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlOpnameWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}
