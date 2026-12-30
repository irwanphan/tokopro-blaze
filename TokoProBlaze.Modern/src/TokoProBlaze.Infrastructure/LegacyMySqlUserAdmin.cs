using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record HakNode(string Label, string Tag, int Depth);
public sealed record UserRights(List<string> Akses, List<string> Baru, List<string> Ubah, List<string> Hapus, List<string> Cetak);
public sealed record UserListItem(string IdUser, string Nama, string Tingkat, bool NonAktif);
public sealed record UserAdminOptions(List<UserListItem> Users, List<string> Divisi, List<CashAccount> Akun, List<string> KodeHarga,
    List<HakNode> Akses, List<HakNode> Data, UserRights Dimiliki, bool SayaSupervisor);
/// <param name="Password">Kosong = password lama dipertahankan.</param>
/// <param name="SalinDari">User baru yang haknya disalin dari user lain ("Copy New").</param>
public sealed record UserDraft(string IdUser, string Nama, string Tingkat, string Password, string Divisi, string NamaPc,
    int MaxCetak, bool NonAktif, UserRights Hak, List<string> Akun, List<string> KodeHarga, string? SalinDari = null);
public sealed record StoredUser(UserDraft Draft, string? Halangan, string Versi);

/// <summary>
/// User &amp; Hak Akses, meniru frmPengguna.vb, lihat docs/user-hak-akses.md. Tanpa kunci enkripsi, password disimpan
/// sebagai MD5 saja (kolom Passwd dikosongkan); TokoPro lama menerima salah satu dari keduanya saat login.
/// </summary>
public sealed class LegacyMySqlUserAdmin(string connectionString, LegacyPasswordCipher? cipher = null)
{
    private const string ChangedByOther = "User sudah diubah atau dihapus user lain. Buka ulang.";
    private static readonly string[] Columns = ["HakAkses", "HakBaru", "HakUbah", "HakHapus", "HakCetak"];
    private static readonly string[] Levels = ["admin", "user", "kasir"];
    private static readonly (List<HakNode> Akses, List<HakNode> Data) Tree = LoadTree();

    /// <summary>Ganti password sendiri, meniru frmUbahPasswd.vb. Tidak perlu hak khusus.</summary>
    public async Task ChangeOwnPasswordAsync(string userId, string oldPassword, string newPassword, string confirmation,
        string workstation, CancellationToken cancellationToken = default)
    {
        // Seperti desktop, ketiganya di-trim.
        (oldPassword, newPassword, confirmation) = (oldPassword.Trim(), newPassword.Trim(), confirmation.Trim());
        await using var work = await Work.OpenAsync(connectionString, userId, cancellationToken);
        var row = await work.Row("SELECT IDUser, Passwd, PasswdMD5 FROM tbuser WHERE IDUser=@cari FOR UPDATE", new() { ["cari"] = userId });
        Require(row is not null, "User tidak ditemukan.");

        var stored = Text(row!["Passwd"]);
        var oldMatches = Text(row["PasswdMD5"]).Trim().Equals(Hash(oldPassword), StringComparison.OrdinalIgnoreCase)
            || (stored.Length > 0 && cipher?.Encrypt(oldPassword) == stored);
        Require(oldPassword.Length > 0 && oldMatches, "Password Lama salah.");
        Require(newPassword.Length > 0, "Password Baru belum diisi.");
        Require(newPassword.Length <= 255, "Password Baru terlalu panjang.");
        Require(newPassword == confirmation, "Konfirmasi salah.");

        await work.Run("UPDATE tbuser SET Passwd=@sandi, PasswdMD5=@md5 WHERE IDUser=@cari",
            new() { ["sandi"] = cipher?.Encrypt(newPassword) ?? "", ["md5"] = Hash(newPassword), ["cari"] = userId });
        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Ubah Password', @user, 'PASSWORD', CURDATE(), CURTIME(), '', '')
            """, new() { ["user"] = Text(row["IDUser"]), ["komputer"] = workstation });
        await work.CommitAsync();
    }

    private static string Hash(string password) => Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(password)));

    public async Task<UserAdminOptions> OptionsAsync(string actorId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var actor = await ActorAsync(work, actorId);
        var users = await work.Rows("SELECT IDUser, Nama, Tingkat, bNonAktif FROM tbuser ORDER BY IDUser");
        var divisions = await work.Rows("SELECT Kode FROM tbdivisi ORDER BY Kode");
        var accounts = await work.Rows("SELECT Kode, Nama FROM tbakun WHERE bRekeningKas='1' AND bMaster='0' ORDER BY Kode");
        var prices = await work.Rows("SELECT Kode FROM tbkodehargajual ORDER BY Kode");
        return new UserAdminOptions(
            users.Select(r => new UserListItem(Text(r["IDUser"]), Text(r["Nama"]), Text(r["Tingkat"]), Text(r["bNonAktif"]) == "1")).ToList(),
            divisions.Select(r => Text(r["Kode"])).ToList(),
            accounts.Select(r => new CashAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList(),
            prices.Select(r => Text(r["Kode"])).ToList(),
            Tree.Akses, Tree.Data, Rights(actor), Text(actor["Tingkat"]) == "supervisor");
    }

    public async Task<StoredUser> LoadAsync(string actorId, string idUser, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, idUser, cancellationToken);
        var actor = await ActorAsync(work, actorId);
        var row = await FindAsync(work, idUser) ?? throw new PurchaseRejectedException("User tidak ditemukan.");
        var limit = await work.Row("SELECT KodeAkun, KodeHargaJual FROM tbuser_aksesbatas WHERE IDUser=@id", new() { ["id"] = idUser });
        var draft = new UserDraft(Text(row["IDUser"]), Text(row["Nama"]), Text(row["Tingkat"]), "", Division(Text(row["Catatan"])),
            Text(row["NamaPC"]), (int)Number(row["MaxCetakTransaksi"]), Text(row["bNonAktif"]) == "1", Rights(row),
            Split(limit is null ? "" : Text(limit["KodeAkun"])), Split(limit is null ? "" : Text(limit["KodeHargaJual"])));
        return new StoredUser(draft, Blocked(row, actor), Version(row, limit));
    }

    public async Task SaveAsync(UserDraft draft, string? versi, string actorId, string workstation, CancellationToken cancellationToken = default)
    {
        Require(draft.IdUser.Length > 0, "ID User belum diisi.");
        Require(draft.IdUser.Length <= 50 && draft.IdUser.IndexOfAny(['|', '\'', '\\']) < 0, "ID User terlalu panjang atau memakai karakter yang tidak boleh.");
        Require(draft.Nama.Length > 0, "Nama belum diisi.");
        Require(draft.Tingkat != "supervisor", "Tidak dapat menyimpan supervisor.");
        Require(Levels.Contains(draft.Tingkat), "Tingkat belum dipilih.");
        Require(draft.MaxCetak is >= 0 and <= 9999, "Maksimal cetak harus 0 sampai 9999.");

        await using var work = await Work.OpenAsync(connectionString, draft.IdUser, cancellationToken);
        var actor = await ActorAsync(work, actorId);
        Require(draft.Tingkat != "admin" || Text(actor["Tingkat"]) == "supervisor", "Anda tidak dapat menyimpan admin.");
        Require(draft.Divisi == "" || await work.Row("SELECT Kode FROM tbdivisi WHERE Kode=@kode", new() { ["kode"] = draft.Divisi }) is not null,
            "Divisi tidak ditemukan.");

        var existing = await FindAsync(work, draft.IdUser);
        Dictionary<string, object>? source = null;
        var before = "";
        if (versi is null)
        {
            Require(existing is null, $"ID User '{draft.IdUser}' sudah digunakan.");
            Require(draft.Password.Length > 0, "Password belum diisi.");
            if (!string.IsNullOrEmpty(draft.SalinDari))
            {
                source = await FindAsync(work, draft.SalinDari) ?? throw new PurchaseRejectedException("User yang disalin tidak ditemukan.");
            }
        }
        else
        {
            Require(existing is not null, ChangedByOther);
            var limit = await work.Row("SELECT KodeAkun, KodeHargaJual FROM tbuser_aksesbatas WHERE IDUser=@id", new() { ["id"] = draft.IdUser });
            Require(Version(existing!, limit) == versi, ChangedByOther);
            var blocked = Blocked(existing!, actor);
            Require(blocked is null, blocked ?? "");
            before = Summary(Text(existing!["IDUser"]), Text(existing["Nama"]), Text(existing["Tingkat"]), Division(Text(existing["Catatan"])));
        }

        var wanted = new[] { draft.Hak.Akses, draft.Hak.Baru, draft.Hak.Ubah, draft.Hak.Hapus, draft.Hak.Cetak };
        var rights = new string[Columns.Length];
        for (var i = 0; i < Columns.Length; i++)
        {
            var tree = i == 0 ? Tree.Akses : Tree.Data;
            var baseText = existing is not null ? Text(existing[Columns[i]]) : source is not null ? Text(source[Columns[i]]) : "";
            rights[i] = Merge(baseText, wanted[i] ?? [], tree, Split(Text(actor[Columns[i]])),
                existing is null ? [] : Split(Text(existing[Columns[i]])));
        }

        var values = new Dictionary<string, object?>
        {
            ["id"] = draft.IdUser, ["nama"] = draft.Nama, ["tingkat"] = draft.Tingkat, ["akses"] = rights[0], ["baru"] = rights[1],
            ["ubah"] = rights[2], ["hapus"] = rights[3], ["cetak"] = rights[4], ["nonaktif"] = draft.NonAktif ? "1" : "0",
            ["max"] = draft.MaxCetak, ["catatan"] = "{" + draft.Divisi + "}", ["pc"] = draft.NamaPc,
            ["md5"] = draft.Password.Length == 0 ? "" : Hash(draft.Password),
            ["sandi"] = draft.Password.Length == 0 ? "" : cipher?.Encrypt(draft.Password) ?? "",
        };

        try
        {
            if (existing is null) await work.Run("INSERT INTO tbuser (IDUser, bNonAktif, Catatan) VALUES (@id,'0','')", values);
            var password = draft.Password.Length == 0 ? "" : " Passwd=@sandi, PasswdMD5=@md5,";
            await work.Run($"""
                UPDATE tbuser SET Nama=@nama,{password} Tingkat=@tingkat, HakAkses=@akses, HakBaru=@baru, HakUbah=@ubah, HakHapus=@hapus,
                  HakCetak=@cetak, HakPOS=IFNULL(HakPOS,''), bNonAktif=@nonaktif, MaxCetakTransaksi=@max, Catatan=@catatan, NamaPC=@pc
                WHERE IDUser=@id
                """, values);
            await work.Run("DELETE FROM tbuser_aksesbatas WHERE IDUser=@id", values);
            await work.Run("INSERT INTO tbuser_aksesbatas VALUES (@id, @akun, @harga)", new()
            {
                ["id"] = draft.IdUser, ["akun"] = Wrap(draft.Akun), ["harga"] = Wrap(draft.KodeHarga),
            });

            var after = Summary(draft.IdUser, draft.Nama, draft.Tingkat, draft.Divisi);
            await LogAsync(work, actorId, workstation, versi is null ? "BARU" : "UBAH", draft.IdUser,
                versi is null ? after : before, versi is null ? "" : after);
            await work.CommitAsync();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"ID User '{draft.IdUser}' sudah digunakan.");
        }
    }

    public async Task DeleteAsync(string idUser, string versi, string actorId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, idUser, cancellationToken);
        var actor = await ActorAsync(work, actorId);
        var row = await FindAsync(work, idUser) ?? throw new PurchaseRejectedException(ChangedByOther);
        var limit = await work.Row("SELECT KodeAkun, KodeHargaJual FROM tbuser_aksesbatas WHERE IDUser=@id", new() { ["id"] = idUser });
        Require(Version(row, limit) == versi, ChangedByOther);
        var blocked = Blocked(row, actor);
        Require(blocked is null, blocked ?? "");
        Require(!idUser.Equals(actorId, StringComparison.OrdinalIgnoreCase), "Tidak dapat menghapus user yang sedang dipakai.");
        try
        {
            await work.Run("DELETE FROM tbuser WHERE IDUser=@id", new() { ["id"] = idUser });
            await LogAsync(work, actorId, workstation, "HAPUS", Text(row["IDUser"]), "", "");
            await work.CommitAsync();
        }
        catch (MySqlException ex) when (ex.ErrorCode is MySqlErrorCode.RowIsReferenced2 or MySqlErrorCode.RowIsReferenced)
        {
            throw new PurchaseRejectedException($"Tidak dapat menghapus {idUser}, sudah ada data yang menggunakan user ini.");
        }
    }

    /// <summary>
    /// Teks hak lama dipertahankan urutannya (termasuk kode dari TokoPro versi baru yang tidak dikenal di sini);
    /// yang dilepas dibuang, yang baru dicentang ditambahkan di belakang. Tidak bisa memberi hak yang tidak dimiliki sendiri.
    /// </summary>
    private static string Merge(string baseText, List<string> wanted, List<HakNode> tree, List<string> actor, List<string> current)
    {
        var known = tree.Select(n => n.Tag).Where(t => t != "").ToHashSet(StringComparer.OrdinalIgnoreCase);
        var chosen = wanted.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var allowed = actor.Concat(current).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Require(chosen.All(t => known.Contains(t) && allowed.Contains(t)) , "Anda tidak bisa memberi hak yang tidak Anda punya.");

        var parts = (baseText.Length == 0 ? "|" : baseText).Split('|').ToList();
        var kept = parts.Where(p => p == "" || (allowed.Contains(p) && (!known.Contains(p) || chosen.Contains(p)))).ToList();
        var present = kept.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = tree.Select(n => n.Tag).Where(t => chosen.Contains(t) && !present.Contains(t)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (added.Count > 0)
        {
            if (kept.Count > 1 && kept[^1] == "") kept.RemoveAt(kept.Count - 1);
            if (kept.Count == 0) kept.Add("");
            kept.AddRange(added);
            kept.Add("");
        }

        var text = string.Join("|", kept);
        return text.Length == 0 ? "|" : text;
    }

    private static async Task<Dictionary<string, object>> ActorAsync(Work work, string actorId)
    {
        var actor = await FindAsync(work, actorId);
        Require(actor is not null && Split(Text(actor["HakAkses"])).Contains("USERHAK"), "User ini tidak berhak membuka User & Hak Akses.");
        return actor!;
    }

    private static Task<Dictionary<string, object>?> FindAsync(Work work, string id) =>
        work.Row("SELECT * FROM tbuser WHERE IDUser=@cari", new() { ["cari"] = id });

    private static string? Blocked(Dictionary<string, object> target, Dictionary<string, object> actor) => Text(target["Tingkat"]) switch
    {
        "supervisor" => "Supervisor tidak dapat diubah atau dihapus.",
        "admin" when Text(actor["Tingkat"]) != "supervisor" => "Anda tidak dapat mengubah admin.",
        _ => null,
    };

    private static UserRights Rights(Dictionary<string, object> row) => new(Split(Text(row["HakAkses"])), Split(Text(row["HakBaru"])),
        Split(Text(row["HakUbah"])), Split(Text(row["HakHapus"])), Split(Text(row["HakCetak"])));

    private static string Version(Dictionary<string, object> row, Dictionary<string, object>? limit)
    {
        var all = string.Join("\u001f", row.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => Text(p.Value)))
            + "\u001f" + (limit is null ? "" : Text(limit["KodeAkun"]) + "\u001f" + Text(limit["KodeHargaJual"]));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(all)))[..24];
    }

    private static List<string> Split(string text) => text.Split('|', StringSplitOptions.RemoveEmptyEntries).ToList();
    private static string Wrap(List<string>? codes) => string.Concat((codes ?? []).Select(c => "|" + c + "|"));
    private static string Division(string catatan)
    {
        var start = catatan.IndexOf('{');
        var end = start < 0 ? -1 : catatan.IndexOf('}', start);
        return end < 0 ? "" : catatan[(start + 1)..end];
    }

    private static string Summary(string id, string name, string level, string division) => $"{id}|{name}|{level}|{division}";

    private static Task LogAsync(Work work, string userId, string workstation, string type, string target, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'User & Hak Akses', @target, @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """, new() { ["user"] = userId, ["komputer"] = workstation, ["target"] = target, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static (List<HakNode>, List<HakNode>) LoadTree()
    {
        using var stream = typeof(LegacyMySqlUserAdmin).Assembly.GetManifestResourceStream("TokoProBlaze.Infrastructure.HakAkses.json")!;
        var data = JsonSerializer.Deserialize<Dictionary<string, List<HakNode>>>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        return (data["akses"], data["data"]);
    }

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}
