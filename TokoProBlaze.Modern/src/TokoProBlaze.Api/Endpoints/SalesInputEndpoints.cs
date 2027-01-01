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
        NoPO = draft.NoPO?.Trim() ?? "",
        Items = (draft.Items ?? []).Select(i => i with { Diskon = i.Diskon?.Trim() ?? "", NoPacking = i.NoPacking?.Trim() ?? "" }).ToList(),
        Biaya = draft.Biaya?.Select(c => c with { KodeAkun = c.KodeAkun?.Trim() ?? "", Catatan = c.Catatan?.Trim() ?? "", PersenPajak = c.PersenPajak ?? "" }).ToList(),
    };

    private static async Task<IResult> Guarded<T>(Func<Task<T>> action)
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

    private static async Task<string?> ApproverAsync(string? password, LegacyMySqlUserRepository users, CancellationToken cancellationToken) =>
        string.IsNullOrEmpty(password)
            ? null
            : await users.FindApproverAsync(password, "LL_OVERPAYPIUTANG", cancellationToken)
                ?? throw new PurchaseRejectedException("Password salah atau usernya tidak berhak.");

    public static void MapSalesInput(this RouteGroupBuilder api)
    {
        var input = api.MapGroup("/sales-input");
        input.MapGet("/options", async (LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok(await lookup.OptionsAsync(cancellationToken)));
        input.MapGet("/next-number", async (DateTime date, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok(new { number = await lookup.NextNumberAsync(date, cancellationToken) }));
        input.MapGet("/items", async (string? q, string? harga, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok(await lookup.ItemsAsync(q ?? "", harga ?? "", cancellationToken)));
        input.MapGet("/orders", async (string customer, string? harga, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok(await lookup.OpenOrdersAsync(customer, harga ?? "", cancellationToken)));
        input.MapGet("/deliveries", async (string customer, string? harga, string? no, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Results.Ok(await lookup.OpenDeliveriesAsync(customer, harga ?? "", no ?? "", cancellationToken)));
        input.MapGet("/consignments", async (string customer, string? harga, string? no, LegacyMySqlSalesLookup lookup, LegacyMySqlConsignmentReturnWriter consignments, CancellationToken cancellationToken) =>
        {
            var lines = await consignments.OutstandingAsync(false, customer, no ?? "", cancellationToken);
            var items = lines.Count == 0 ? [] : await lookup.ItemsByCodeAsync(lines.Select(l => l.KodeBarang).Distinct().ToList(), harga ?? "", cancellationToken);
            return Results.Ok(new { Lines = lines, Items = items });
        });
        input.MapGet("/invoice", (string no, LegacyMySqlSalesWriter writer, LegacyMySqlSalesLookup lookup, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                var stored = await writer.LoadAsync(no, cancellationToken);
                var options = await lookup.OptionsAsync(cancellationToken);
                var price = options.Customers.FirstOrDefault(c => c.Kode == stored.Draft.KodePelanggan)?.KodeHarga ?? "";
                var items = await lookup.ItemsByCodeAsync(stored.Draft.Items.Select(i => i.KodeBarang).Distinct().ToList(), price, cancellationToken);
                return new { stored.Draft, stored.Versi, Items = items };
            }));
        input.MapPost("/preview", (SalesDraft draft, int? versi, LegacyMySqlSalesWriter writer, CancellationToken cancellationToken) =>
            Guarded(() => writer.PreviewAsync(Clean(draft), versi, cancellationToken)));
        input.MapPost("/save", (SalesSaveRequest request, HttpContext http, LegacyMySqlSalesWriter writer, LegacyMySqlUserRepository users, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.SaveAsync(Clean(request.Draft), http.UserId(), "BLAZE-WEB",
                await ApproverAsync(request.Password, users, cancellationToken), cancellationToken)));
        input.MapPost("/update", (SalesSaveRequest request, int versi, HttpContext http, LegacyMySqlSalesWriter writer, LegacyMySqlUserRepository users, CancellationToken cancellationToken) =>
            Guarded(async () => await writer.UpdateAsync(Clean(request.Draft), versi, http.UserId(), "BLAZE-WEB",
                await ApproverAsync(request.Password, users, cancellationToken), cancellationToken)));
        input.MapPost("/delete", (string no, int versi, HttpContext http, LegacyMySqlSalesWriter writer, CancellationToken cancellationToken) =>
            Guarded(async () =>
            {
                await writer.DeleteAsync(no, versi, http.UserId(), "BLAZE-WEB", cancellationToken);
                return new { no };
            }));
    }
}
