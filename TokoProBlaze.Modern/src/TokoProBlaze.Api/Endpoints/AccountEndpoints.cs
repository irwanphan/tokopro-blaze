using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class AccountEndpoints
{
    public static void MapAccounts(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/chart-of-accounts");
        group.MapGet("", async (LegacyMySqlAccountWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.ListAsync(cancellationToken)));
        MapSubGroups(group);
        group.MapGet("/options", async (LegacyMySqlAccountWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.OptionsAsync(cancellationToken)));
        group.MapGet("/item", (string kode, LegacyMySqlAccountWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.LoadAsync(kode, cancellationToken)));
        group.MapPost("/save", (AccountDraft draft, string? lama, int? versi, HttpContext http, LegacyMySqlAccountWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.SaveAsync(Clean(draft), lama, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.Kode };
            }));
        group.MapPost("/delete", (string kode, int versi, HttpContext http, LegacyMySqlAccountWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(kode, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { Kode = kode };
            }));
    }

    private static void MapSubGroups(RouteGroupBuilder group)
    {
        group.MapGet("/sub-groups", async (LegacyMySqlAccountWriter writer, CancellationToken cancellationToken) =>
            Results.Ok(await writer.SubGroupsAsync(cancellationToken)));
        group.MapPost("/sub-groups/save", (SubGroup draft, string? lama, HttpContext http, LegacyMySqlAccountWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                var clean = draft with { Kode = draft.Kode?.Trim() ?? "", Nama = draft.Nama?.Trim() ?? "", Label = draft.Label?.Trim() ?? "" };
                await writer.SaveSubGroupAsync(clean, lama, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { clean.Kode };
            }));
        group.MapPost("/sub-groups/delete", (string kode, int versi, HttpContext http, LegacyMySqlAccountWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteSubGroupAsync(kode, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { Kode = kode };
            }));
    }

    private static AccountDraft Clean(AccountDraft draft) => draft with
    {
        Kode = draft.Kode?.Trim() ?? "",
        Nama = draft.Nama?.Trim() ?? "",
        Kelompok = draft.Kelompok ?? "",
        SubKelompok = draft.SubKelompok ?? "",
        Normal = draft.Normal ?? "",
        MataUang = draft.MataUang ?? "",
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
}
