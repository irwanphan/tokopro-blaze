using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class PromoEndpoints
{
    private static PromoDraft Clean(PromoDraft draft) => draft with
    {
        Kode = draft.Kode?.Trim() ?? "",
        JenisKepada = draft.JenisKepada ?? "",
        JenisTerjual = draft.JenisTerjual ?? "",
        Gabung = draft.Gabung ?? "0",
        Kepada = (draft.Kepada ?? []).Where(v => !string.IsNullOrWhiteSpace(v)).Distinct().ToList(),
        Terjual = (draft.Terjual ?? []).Where(v => !string.IsNullOrWhiteSpace(v)).Distinct().ToList(),
        Tiers = (draft.Tiers ?? []).Select(t => t with
        {
            SyaratJenis = t.SyaratJenis ?? "", Kelipatan = t.Kelipatan ?? "0", SyaratSatuan = t.SyaratSatuan ?? "",
            BonusJenis = t.BonusJenis ?? "", BonusValue = t.BonusValue ?? "", BonusJumlah = t.BonusJumlah ?? "", BonusSatuan = t.BonusSatuan ?? "",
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

    public static void MapPromos(this RouteGroupBuilder api)
    {
        var promos = api.MapGroup("/promos");
        promos.MapGet("", async (LegacyMySqlPromoWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(cancellationToken)));
        promos.MapGet("/choices", async (LegacyMySqlPromoWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ChoicesAsync(cancellationToken)));
        promos.MapGet("/item", (string kode, LegacyMySqlPromoWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(kode, cancellationToken)));
        promos.MapPost("/save", (PromoDraft draft, HttpContext http, LegacyMySqlPromoWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.Kode };
            }));
        promos.MapPost("/update", (PromoDraft draft, string old, string versi, HttpContext http, LegacyMySqlPromoWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.UpdateAsync(old, Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.Kode };
            }));
        promos.MapPost("/delete", (string kode, string versi, HttpContext http, LegacyMySqlPromoWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(kode, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { Kode = kode };
            }));
    }
}
