using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public sealed record PasswordChange(string? Lama, string? Baru, string? Konfirmasi);

public static class UserAdminEndpoints
{
    public static void MapUserAdmin(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/users");
        group.MapPost("/password", (PasswordChange change, HttpContext http, LegacyMySqlUserAdmin users, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await users.ChangeOwnPasswordAsync(http.UserId(), change.Lama ?? "", change.Baru ?? "", change.Konfirmasi ?? "",
                    "BLAZE-WEB", cancellationToken);
                return new { IdUser = http.UserId() };
            }));
        group.MapGet("/options", (HttpContext http, LegacyMySqlUserAdmin users, CancellationToken cancellationToken) =>
            Guarded(async () => await users.OptionsAsync(http.UserId(), cancellationToken)));
        group.MapGet("/item", (string id, HttpContext http, LegacyMySqlUserAdmin users, CancellationToken cancellationToken) =>
            Guarded(async () => await users.LoadAsync(http.UserId(), id, cancellationToken)));
        group.MapPost("/save", (UserDraft draft, string? versi, HttpContext http, LegacyMySqlUserAdmin users, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await users.SaveAsync(Clean(draft), versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { draft.IdUser };
            }));
        group.MapPost("/delete", (string id, string versi, HttpContext http, LegacyMySqlUserAdmin users, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await users.DeleteAsync(id, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { IdUser = id };
            }));
    }

    private static UserDraft Clean(UserDraft draft) => draft with
    {
        IdUser = draft.IdUser?.Trim() ?? "",
        Nama = draft.Nama?.Trim() ?? "",
        Tingkat = draft.Tingkat ?? "",
        Password = draft.Password?.Trim() ?? "",
        Divisi = draft.Divisi?.Trim() ?? "",
        NamaPc = draft.NamaPc?.Trim() ?? "",
        Hak = draft.Hak ?? new([], [], [], [], []),
        Akun = draft.Akun ?? [],
        KodeHarga = draft.KodeHarga ?? [],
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
