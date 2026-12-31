using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace TokoProBlaze.Infrastructure;

public sealed record WaybillSourceRef(string Tipe, string NoForm);

public sealed record WaybillSource(string Tipe, string NoForm, DateTime TglForm, string KodePelanggan, string Pelanggan, string TotalQty, bool Selected);

public sealed record WaybillLine(string NamaBarang, string Qty, string Catatan);

public sealed record WaybillDraft(
    string NoForm, DateTime TglForm, string KodePelanggan, string Alamat, string KodeJasaKirim, string NoKB, string Catatan,
    bool Impor, List<WaybillSourceRef> Sources, List<WaybillLine> Lines);

public sealed record StoredWaybill(WaybillDraft Draft, string Versi);

public sealed record WaybillRow(string NoForm, DateTime TglForm, string Pelanggan, string JasaKirim, string NoKB, string TotalJenis, string Sumber, string Catatan);

public sealed record WaybillCustomer(string Kode, string Nama, string Alamat, string KodeJasaKirim);

public sealed record WaybillOptions(List<WaybillCustomer> Customers, List<string> Couriers, bool BolehUbahImpor);

/// <summary>Surat Jalan, meniru frmSuratJalan.vb. Tidak menyentuh stok maupun jurnal.</summary>
public sealed class LegacyMySqlWaybillWriter(string connectionString)
{
    private const string TooLate = "Surat Jalan sudah diubah user lain. Buka ulang.";

    public async Task<List<WaybillRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT s.NoForm, s.TglForm, IFNULL(p.Nama,'') Pelanggan, IFNULL(s.KodeJasaKirim,'') JasaKirim, IFNULL(s.NoKB,'') NoKB,
              IFNULL(s.TotalJenis,'') TotalJenis, IFNULL(s.Catatan,'') Catatan,
              CONCAT_WS(', ', (SELECT GROUP_CONCAT(NoForm SEPARATOR ', ') FROM tbfakturjual f WHERE f.SJ_NoForm=s.NoForm),
                (SELECT GROUP_CONCAT(NoForm SEPARATOR ', ') FROM tbkirimbarang k WHERE k.SJ_NoForm=s.NoForm)) Sumber
            FROM tbsj s LEFT JOIN tbpelanggan p ON p.Kode=s.KodePelanggan
            WHERE s.TglForm BETWEEN @dari AND @sampai ORDER BY s.TglForm DESC, s.NoForm DESC LIMIT 5000
            """, new() { ["dari"] = from.Date, ["sampai"] = to.Date });
        return rows.Select(r => new WaybillRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Pelanggan"]), Text(r["JasaKirim"]),
            Text(r["NoKB"]), Text(r["TotalJenis"]), Text(r["Sumber"]), Text(r["Catatan"]))).ToList();
    }

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "SJ/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbsj WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<WaybillOptions> OptionsAsync(string userId, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var customers = await work.Rows("SELECT Kode, Nama, Alamat, Kota, Telp, NoHP, KodeJasaKirim FROM tbpelanggan WHERE IFNULL(bNonAktif,'0')<>'1' ORDER BY Nama");
        var couriers = await work.Rows("SELECT Kode FROM tbjasakirim ORDER BY Kode");
        var user = await work.Row("SELECT IFNULL(HakAkses,'') Akses FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId });
        return new WaybillOptions(
            customers.Select(c =>
            {
                var (phone, mobile) = (Text(c["Telp"]), Text(c["NoHP"]));
                // Susunan alamat tujuan sama dengan InputPelanggan.
                var address = $"{Text(c["Alamat"])}\r\n{Text(c["Kota"])}\r\n{phone}{(phone + mobile != "" ? " / " : "")}{mobile}";
                return new WaybillCustomer(Text(c["Kode"]), Text(c["Nama"]), address, Text(c["KodeJasaKirim"]));
            }).ToList(),
            couriers.Select(c => Text(c["Kode"])).ToList(),
            user is not null && Text(user["Akses"]).Contains("|LL_UBAHSJIMPOR|"));
    }

    /// <summary>Faktur dan pengiriman milik surat jalan ini, ditambah yang belum punya surat jalan 30 hari ke belakang.</summary>
    public async Task<List<WaybillSource>> SourcesAsync(string customer, string noForm, DateTime date, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        return await ReadSourcesAsync(work, await ReadSettingsAsync(work), customer, noForm, date.Date);
    }

    /// <summary>Rekap barang dari faktur dan pengiriman yang dipilih ("Impor Item").</summary>
    public async Task<List<WaybillLine>> RecapAsync(List<WaybillSourceRef> sources, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return await ReadRecapAsync(work, await ReadSettingsAsync(work), sources);
    }

    public async Task<StoredWaybill> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, lines, sources) = await ReadAsync(work);
        return new StoredWaybill(new WaybillDraft(noForm, Date(header["TglForm"]), Text(header["KodePelanggan"]), Text(header["AlamatTujuan"]),
            Text(header["KodeJasaKirim"]), Text(header["NoKB"]), Text(header["Catatan"]), Flag(header["bImporItem"]), sources, lines),
            Version(header, lines, sources));
    }

    public async Task SaveAsync(WaybillDraft draft, string? versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        var settings = await ReadSettingsAsync(work);
        var edit = versi is not null;
        var date = draft.TglForm.Date;
        Dictionary<string, object>? before = null;
        List<WaybillLine> stored = [];
        var beforeName = "";
        if (edit)
        {
            (before, stored, var oldSources) = await ReadAsync(work);
            Require(Version(before, stored, oldSources) == versi, TooLate);
            await RequireRightAsync(work, userId, "HakUbah", before);
            await RequireOpenPeriodAsync(work, Date(before["TglForm"]));
            beforeName = Text(before["Pelanggan"]);
        }
        else
        {
            await RequireRightAsync(work, userId, "HakBaru", null);
        }

        await RequireOpenPeriodAsync(work, date);

        var noForm = draft.NoForm.Trim();
        var address = draft.Alamat.ReplaceLineEndings("\r\n").Trim('\r', '\n');
        var note = draft.Catatan.ReplaceLineEndings("\r\n").Trim('\r', '\n');
        Require(noForm.Length is > 0 and <= 100, "No Form belum diisi.");
        Require(address.Length <= 255, "Alamat tujuan paling panjang 255 huruf.");
        Require(note.Length <= 255, "Catatan paling panjang 255 huruf.");
        Require(draft.NoKB.Trim().Length <= 50, "No. Kendaraan paling panjang 50 huruf.");
        Require(edit || await work.Row("SELECT NoForm FROM tbsj WHERE NoForm=@noForm") is null, $"No Form '{noForm}' sudah digunakan.");

        var customerName = "";
        if (draft.KodePelanggan != "")
        {
            var customer = await work.Row("SELECT Nama FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = draft.KodePelanggan })
                ?? throw new PurchaseRejectedException("Pelanggan tidak ditemukan.");
            customerName = Text(customer["Nama"]);
        }

        Require(draft.KodeJasaKirim == "" || await work.Row("SELECT Kode FROM tbjasakirim WHERE Kode=@kode", new() { ["kode"] = draft.KodeJasaKirim }) is not null,
            "Jasa kirim tidak ditemukan.");

        var lines = draft.Lines.Where(l => l.NamaBarang != "" || l.Qty != "" || l.Catatan != "").ToList();
        Require(lines.Count > 0, "Barang belum diisi.");
        Require(lines.All(l => l.NamaBarang.Length <= 255 && l.Qty.Length <= 50 && l.Catatan.Length <= 255), "Isian barang terlalu panjang.");

        var available = await ReadSourcesAsync(work, settings, draft.KodePelanggan, edit ? noForm : "", date);
        var chosen = draft.Sources.Distinct().ToList();
        foreach (var source in chosen)
        {
            Require(available.Any(a => a.Tipe == source.Tipe && a.NoForm == source.NoForm),
                $"{source.NoForm} tidak bisa dipilih (sudah punya Surat Jalan lain, pelanggan lain, atau lewat 30 hari).");
        }

        // Tanpa LL_UBAHSJIMPOR, nama dan qty hasil impor tidak boleh diketik sendiri.
        if (draft.Impor && !(await UserAsync(work, userId, "HakAkses")).Contains("|LL_UBAHSJIMPOR|"))
        {
            static IEnumerable<(string, string)> Key(IEnumerable<WaybillLine> source) => source.Select(l => (l.NamaBarang, l.Qty));
            Require(Key(lines).SequenceEqual(Key(stored)) || Key(lines).SequenceEqual(Key(await ReadRecapAsync(work, settings, chosen))),
                "Barang hasil impor tidak boleh diubah. Ambil ulang barangnya.");
        }

        var values = new Dictionary<string, object?>
        {
            ["noForm"] = noForm, ["tanggal"] = date, ["pelanggan"] = draft.KodePelanggan == "" ? null : draft.KodePelanggan,
            ["alamat"] = address, ["kirim"] = draft.KodeJasaKirim == "" ? null : draft.KodeJasaKirim, ["nokb"] = draft.NoKB.Trim(),
            ["total"] = Totals(lines), ["impor"] = draft.Impor ? "1" : "0", ["catatan"] = note,
        };
        if (!edit) await work.Run("INSERT INTO tbsj (NoForm, TglForm, NoPrefix, bCetak) VALUES (@noForm, @tanggal, '', '0')", values);
        await work.Run("""
            UPDATE tbsj SET TglForm=@tanggal, NoPrefix='', KodePelanggan=@pelanggan, AlamatTujuan=@alamat, KodeJasaKirim=@kirim, NoKB=@nokb,
              TotalJenis=@total, bImporItem=@impor, Catatan=@catatan WHERE NoForm=@noForm
            """, values);
        await work.Run("DELETE FROM tbsj_item WHERE NoForm=@noForm", values);
        for (var i = 0; i < lines.Count; i++)
        {
            await work.Run("INSERT INTO tbsj_item (NoForm, NoItem, NamaBarang, Qty, CatatanItem) VALUES (@noForm, @no, @nama, @qty, @ket)",
                new() { ["noForm"] = noForm, ["no"] = i + 1, ["nama"] = lines[i].NamaBarang, ["qty"] = lines[i].Qty, ["ket"] = lines[i].Catatan });
        }

        await work.Run("UPDATE tbfakturjual SET SJ_NoForm=NULL WHERE SJ_NoForm=@noForm", values);
        await work.Run("UPDATE tbkirimbarang SET SJ_NoForm=NULL WHERE SJ_NoForm=@noForm", values);
        foreach (var source in chosen)
        {
            await work.Run($"UPDATE {(source.Tipe == "FJ" ? "tbfakturjual" : "tbkirimbarang")} SET SJ_NoForm=@noForm WHERE NoForm=@sumber",
                new() { ["noForm"] = noForm, ["sumber"] = source.NoForm });
        }

        var after = $"{customerName}|{Totals(lines)}";
        await LogAsync(work, userId, workstation, edit ? "UBAH" : "BARU", noForm, date,
            edit ? $"{noForm} [{Day(Date(before!["TglForm"]))}]|{beforeName}|{Text(before["TotalJenis"])}" : after,
            edit ? $"{noForm} [{Day(date)}]|{after}" : "");
        await work.CommitAsync();
    }

    public async Task DeleteAsync(string noForm, string versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, lines, sources) = await ReadAsync(work);
        Require(Version(header, lines, sources) == versi, TooLate);
        await RequireRightAsync(work, userId, "HakHapus", header);
        await RequireOpenPeriodAsync(work, Date(header["TglForm"]));
        // Barang ikut terhapus dan SJ_NoForm di faktur/pengiriman dikosongkan oleh foreign key.
        await work.Run("DELETE FROM tbsj WHERE NoForm=@noForm");
        await LogAsync(work, userId, workstation, "HAPUS", noForm, Date(header["TglForm"]), $"{Text(header["Pelanggan"])}|{Text(header["TotalJenis"])}", "");
        await work.CommitAsync();
    }

    private static async Task<(Dictionary<string, object> Header, List<WaybillLine> Lines, List<WaybillSourceRef> Sources)> ReadAsync(Work work)
    {
        var header = await work.Row("SELECT s.*, IFNULL(p.Nama,'') Pelanggan FROM tbsj s LEFT JOIN tbpelanggan p ON p.Kode=s.KodePelanggan WHERE s.NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Surat Jalan tidak ditemukan.");
        var lines = await work.Rows("SELECT NamaBarang, Qty, CatatanItem FROM tbsj_item WHERE NoForm=@noForm ORDER BY NoItem");
        var sources = await work.Rows("""
            SELECT 'FJ' Tipe, NoForm FROM tbfakturjual WHERE SJ_NoForm=@noForm
            UNION ALL SELECT 'KB', NoForm FROM tbkirimbarang WHERE SJ_NoForm=@noForm
            """);
        return (header,
            lines.Select(l => new WaybillLine(Text(l["NamaBarang"]), Text(l["Qty"]), Text(l["CatatanItem"]))).ToList(),
            sources.Select(s => new WaybillSourceRef(Text(s["Tipe"]), Text(s["NoForm"]))).ToList());
    }

    private static string Version(Dictionary<string, object> header, List<WaybillLine> lines, List<WaybillSourceRef> sources)
    {
        var text = string.Join('\u001f', header.OrderBy(p => p.Key, StringComparer.Ordinal).Where(p => p.Key != "bCetak").Select(p => Text(p.Value)))
            + string.Join('\u001f', lines) + string.Join('\u001f', sources);
        return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(text)));
    }

    private static async Task<string> ReadSettingsAsync(Work work)
    {
        var settings = Text((await work.Row("SELECT SettingLain FROM tbumum LIMIT 1"))!["SettingLain"]);
        foreach (var unsupported in new[] { "|bPakaiCabang|", "|PAKAIQTYB|", "|1SJ1FJ|" })
        {
            Require(!settings.Contains(unsupported, StringComparison.OrdinalIgnoreCase),
                $"Pengaturan {unsupported.Trim('|')} belum didukung; simpan lewat TokoPro lama.");
        }

        var format = settings.IndexOf("|FormatItemSJ=", StringComparison.OrdinalIgnoreCase);
        Require(format < 0 || settings[(format + "|FormatItemSJ=".Length)..].StartsWith('|'),
            "Format nama barang Surat Jalan belum didukung; simpan lewat TokoPro lama.");
        return settings;
    }

    private static async Task<List<WaybillSource>> ReadSourcesAsync(Work work, string settings, string customer, string noForm, DateTime date)
    {
        var later = settings.Contains("|SJPILIHFJL|", StringComparison.OrdinalIgnoreCase);
        string Select(string type, string table, bool linked, string extra) => $"""
            SELECT '{type}' Tipe, t.NoForm, t.TglForm, t.KodePelanggan, p.Nama, IFNULL(t.TotalQty,'') TotalQty, {(linked ? 1 : 0)} Dipilih
            FROM {table} t JOIN tbpelanggan p ON p.Kode=t.KodePelanggan
            WHERE {(linked ? "t.SJ_NoForm=@noForm" : "t.SJ_NoForm IS NULL AND t.TglForm>=@awal" + extra)}
              AND (@pelanggan='' OR t.KodePelanggan=@pelanggan)
            """;
        var queries = new List<string>
        {
            Select("FJ", "tbfakturjual", true, ""), Select("KB", "tbkirimbarang", true, ""),
            Select("FJ", "tbfakturjual", false, $" AND t.TipeForm='FJ' AND t.TipeKirim='{(later ? "L" : "I")}' AND t.bPiutangAwal='0'"),
        };
        if (!later) queries.Add(Select("KB", "tbkirimbarang", false, ""));
        var rows = await work.Rows(string.Join(" UNION ALL ", queries.Select(q => $"({q})")) + " ORDER BY Dipilih DESC, NoForm",
            new() { ["noForm"] = noForm, ["awal"] = date.AddDays(-30), ["pelanggan"] = customer });
        return rows.Select(r => new WaybillSource(Text(r["Tipe"]), Text(r["NoForm"]), Date(r["TglForm"]), Text(r["KodePelanggan"]),
            Text(r["Nama"]), Text(r["TotalQty"]), Number(r["Dipilih"]) == 1)).ToList();
    }

    private static async Task<List<WaybillLine>> ReadRecapAsync(Work work, string settings, List<WaybillSourceRef> sources)
    {
        if (sources.Count == 0) return [];
        var values = new Dictionary<string, object?>();
        string Part(string type, string table)
        {
            var numbers = sources.Where(s => s.Tipe == type).Select((s, i) =>
            {
                values[$"{type}{i}"] = s.NoForm;
                return $"@{type}{i}";
            }).ToList();
            var filter = numbers.Count == 0 ? "1=0" : $"i.NoForm IN ({string.Join(',', numbers)})";
            return $"""
                SELECT b.Kode KodeBarang, b.Nama NamaBarang, i.Qty, i.Satuan, i.QtyK
                FROM {table} i LEFT JOIN tbbarang b ON b.Kode=i.KodeBarang WHERE {filter} AND i.KodePaket IS NULL
                """;
        }

        var items = $"({Part("FJ", "tbfakturjual_item")}) UNION ALL ({Part("KB", "tbkirimbarang_item")})";
        string sql;
        if (settings.Contains("|SJRekapQtyGroupBySatuan|", StringComparison.OrdinalIgnoreCase))
        {
            sql = $"""
                SELECT NamaBarang, CAST(GROUP_CONCAT(Qty SEPARATOR ', ') AS CHAR) Qty FROM
                  (SELECT KodeBarang, NamaBarang, CONCAT(IFNULL(SUM(Qty),0)+'',' ',Satuan) Qty FROM ({items}) tb1
                   GROUP BY KodeBarang, Satuan ORDER BY NamaBarang) tb2
                GROUP BY KodeBarang ORDER BY NamaBarang
                """;
        }
        else
        {
            var company = await work.Row("SELECT SettingLain FROM tbumum LIMIT 1");
            var match = System.Text.RegularExpressions.Regex.Match(Text(company!["SettingLain"]), @"\|QTYPemisahDecimal=([^|]*)\|");
            values["desimal"] = match.Success ? match.Groups[1].Value : "";
            sql = $"""
                SELECT NamaBarang, QTY_FORMAT(KodeBarang, SUM(QtyK), NULL, ', ', @desimal) Qty FROM ({items}) tb1
                GROUP BY KodeBarang ORDER BY NamaBarang
                """;
        }

        var rows = await work.Rows(sql, values);
        return rows.Select(r => new WaybillLine(Text(r["NamaBarang"]), Text(r["Qty"]), "")).ToList();
    }

    /// <summary>TotalJenis seperti desktop: jumlah per satuan, lalu banyaknya baris.</summary>
    private static string Totals(List<WaybillLine> lines)
    {
        var units = new List<string>();
        var totals = new Dictionary<string, decimal>();
        foreach (var line in lines)
        {
            foreach (var part in line.Qty.Split(line.Qty.Contains(", ") ? ',' : '#'))
            {
                var words = part.Trim().Split(' ');
                var number = System.Text.RegularExpressions.Regex.Match(words[0].Replace(',', '.'), @"^-?\d*\.?\d+").Value;
                var unit = words.Length == 2 ? words[1].Trim() : "";
                if (!totals.ContainsKey(unit)) units.Add(unit);
                totals[unit] = totals.GetValueOrDefault(unit)
                    + (decimal.TryParse(number, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : 0);
            }
        }

        var text = string.Join(", ", units.Select(u => $"{totals[u].ToString("0.####", CultureInfo.InvariantCulture)} {u}".Trim()));
        return $"{text} ({lines.Count} jenis)";
    }

    private static async Task<string> UserAsync(Work work, string userId, string column)
    {
        var user = await work.Row($"SELECT IFNULL({column},'') Hak FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId })
            ?? throw new PurchaseRejectedException("User tidak ditemukan.");
        return Text(user["Hak"]);
    }

    private static async Task RequireRightAsync(Work work, string userId, string column, Dictionary<string, object>? header)
    {
        Require((await UserAsync(work, userId, column)).Contains("|SJ|"), "User ini tidak berhak untuk Surat Jalan.");
        Require(header is null || Number(header["bCetak"]) == 0 || (await UserAsync(work, userId, "HakAkses")).Contains("|LL_UBAHCETAK|"),
            "Surat Jalan sudah dicetak; user ini tidak berhak mengubah atau menghapusnya.");
    }

    private static async Task RequireOpenPeriodAsync(Work work, DateTime date)
    {
        var company = await work.Row("SELECT dtStartingPeriod FROM tbumum LIMIT 1");
        Require(date >= Date(company!["dtStartingPeriod"]), "Tanggal sebelum awal periode.");
        Require(await work.Row("SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1' AND ThnBln>=@bulan LIMIT 1",
            new() { ["bulan"] = date.ToString("yyyyMM", CultureInfo.InvariantCulture) }) is null, "Periode tanggal ini sudah tutup buku.");
        await TransactionPeriod.RequireAsync(work, date);
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, string noForm, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Surat Jalan', @nomor, @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["nomor"] = $"{noForm} [{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}]", ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;
    private static bool Flag(object value) => Text(value) is "1" or "True";

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}
