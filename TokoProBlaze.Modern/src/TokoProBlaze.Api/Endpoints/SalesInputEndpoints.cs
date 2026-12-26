using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

/// <param name="Password">Password user berhak, hanya diperlukan kalau pratinjau memberi peringatan.</param>
public sealed record SalesSaveRequest(SalesDraft Draft, string? Password);

public static class SalesInputEndpoints
{
    private static SalesDraft Clean(SalesDraft draft) => draft with
    {
        NoForm = draft.NoForm?.Trim() ?? "",
        Catatan = draft.Catatan?.Trim() ?? "",
        Items = (draft.Items ?? []).Select(i => i with { Diskon = i.Diskon?.Trim() ?? "" }).ToList(),
    };

    private static async Task<IResult> Guarded(Func<Task<SalesTotals>> action)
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

    public static void MapSalesInput(this RouteGroupBuilder api)
    {
        var input = api.MapGroup("/sales-input");
        input.MapGet("/options", async (LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok(await lookup.OptionsAsync(cancellationToken)));
        input.MapGet("/next-number", async (DateTime date, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await lookup.NextNumberAsync(date, cancellationToken) }));
        input.MapGet("/items", async (string? q, string? harga, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok(await lookup.ItemsAsync(q ?? "", harga ?? "", cancellationToken)));
        input.MapPost("/preview", (SalesDraft draft, LegacyMySqlSalesWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.PreviewAsync(Clean(draft), cancellationToken)));
        input.MapPost("/save", (SalesSaveRequest request, HttpContext http, LegacyMySqlSalesWriter writer, LegacyMySqlUserRepository users, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                string? approver = null;
                if (!string.IsNullOrEmpty(request.Password))
                {
                    approver = await users.FindApproverAsync(request.Password, "LL_OVERPAYPIUTANG", cancellationToken)
                        ?? throw new PurchaseRejectedException("Password salah atau usernya tidak berhak.");
                }

                return await writer.SaveAsync(Clean(request.Draft), http.UserId(), "BLAZE-WEB", approver, cancellationToken);
            }));
    }
}
