using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class ConsignmentReturnEndpoints
{
    private static ConsignmentReturnDraft Clean(ConsignmentReturnDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        KodeGudang = draft.KodeGudang ?? "",
        KodePihak = draft.KodePihak ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = (draft.Items ?? []).Select(i => i with { Konsinyasi = i.Konsinyasi ?? "", KodeBarang = i.KodeBarang ?? "", Satuan = i.Satuan ?? "", Catatan = i.Catatan?.Trim() ?? "" }).ToList(),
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

    public static void MapConsignmentReturns(this RouteGroupBuilder api)
    {
        var returns = api.MapGroup("/consignment-returns");
        returns.MapGet("", async (DateTime from, DateTime to, LegacyMySqlConsignmentReturnWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        returns.MapGet("/outstanding", async (string party, bool pemasok, string? no, LegacyMySqlConsignmentReturnWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OutstandingAsync(pemasok, party, no ?? "", cancellationToken)));
        returns.MapGet("/next-number", async (DateTime date, LegacyMySqlConsignmentReturnWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        returns.MapGet("/item", (string no, LegacyMySqlConsignmentReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        returns.MapPost("/save", (ConsignmentReturnDraft draft, HttpContext http, LegacyMySqlConsignmentReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        returns.MapPost("/update", (ConsignmentReturnDraft draft, int versi, HttpContext http, LegacyMySqlConsignmentReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        returns.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlConsignmentReturnWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}
