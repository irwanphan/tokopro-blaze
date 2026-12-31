using System.Security.Cryptography;

namespace TokoProBlaze.Infrastructure;

/// <summary>
/// "Generate PIN" TokoPro (frmGeneratePIN): maksimum 40 PIN enam angka per pengguna di tbuser.PIN, sekali pakai.
/// PIN yang belum terpakai dipertahankan; sisanya diisi PIN baru yang tidak dimiliki pengguna mana pun.
/// </summary>
public sealed class LegacyMySqlPins(string connectionString)
{
    private const int Maximum = 40;

    public async Task<List<string>> ReadAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return await OwnAsync(work, userId, "");
    }

    public async Task<List<string>> GenerateAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var pins = (await OwnAsync(work, userId, " FOR UPDATE")).Take(Maximum).ToList();
        var taken = (await work.Rows("SELECT PIN FROM tbuser")).SelectMany(r => Split(r["PIN"])).ToHashSet();
        var fresh = new List<string>();
        while (pins.Count + fresh.Count < Maximum)
        {
            var pin = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
            if (taken.Add(pin)) fresh.Add(pin);
        }
        fresh.Sort(StringComparer.Ordinal);
        pins.AddRange(fresh);
        await work.Run("UPDATE tbuser SET PIN=@pin WHERE IDUser=@user",
            new() { ["user"] = userId, ["pin"] = string.Concat(pins.Select(p => $"|{p}|")) });
        await work.CommitAsync();
        return pins;
    }

    public async Task ClearAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        await work.Run("UPDATE tbuser SET PIN='' WHERE IDUser=@user", new() { ["user"] = userId });
        await work.CommitAsync();
    }

    private static async Task<List<string>> OwnAsync(Work work, string userId, string locking) =>
        Split((await work.Row("SELECT PIN FROM tbuser WHERE IDUser=@user" + locking, new() { ["user"] = userId }))?["PIN"]).ToList();

    // PIN yang sudah dipakai desktop diganti "||", jadi cukup bagian kosong yang dibuang.
    private static IEnumerable<string> Split(object? value) =>
        (value as string ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries);
}
