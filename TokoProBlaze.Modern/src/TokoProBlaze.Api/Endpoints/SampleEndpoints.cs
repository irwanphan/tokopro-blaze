using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class SampleEndpoints
{
    private static SampleDraft Clean(SampleDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        KodePelanggan = draft.KodePelanggan?.Trim() ?? "",
        Alamat = draft.Alamat ?? "",
        KodeSalesman = draft.KodeSalesman ?? "",
        KodeGudang = draft.KodeGudang ?? "",
        KodeJasaKirim = draft.KodeJasaKirim ?? "",
        KodeAkun = draft.KodeAkun?.Trim(),
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = (draft.Items ?? []).Select(i => i with
        {
            KodeBarang = i.KodeBarang ?? "", Satuan = i.Satuan ?? "", Catatan = i.Catatan?.Trim() ?? "",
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

    public static void MapSamples(this RouteGroupBuilder api)
    {
        var uses = api.MapGroup("/samples");
        uses.MapGet("", async (DateTime from, DateTime to, LegacyMySqlSampleWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(from, to, cancellationToken)));
        uses.MapGet("/next-number", async (DateTime date, LegacyMySqlSampleWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await writer.NextNumberAsync(date, cancellationToken) }));
        uses.MapGet("/choices", async (LegacyMySqlSampleWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ChoicesAsync(cancellationToken)));
        uses.MapGet("/item", (string no, LegacyMySqlSampleWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(no, cancellationToken)));
        uses.MapPost("/save", (SampleDraft draft, HttpContext http, LegacyMySqlSampleWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        uses.MapPost("/update", (SampleDraft draft, int versi, HttpContext http, LegacyMySqlSampleWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.UpdateAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.NoForm };
            }));
        uses.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlSampleWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { NoForm = no };
            }));
    }
}
