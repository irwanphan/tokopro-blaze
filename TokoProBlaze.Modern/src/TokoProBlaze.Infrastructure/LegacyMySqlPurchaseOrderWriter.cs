using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record StoredPurchaseOrder(PurchaseDraft Draft, string Versi);
public sealed record PurchaseOrderRow(string NoForm, DateTime TglForm, string Pemasok, string Gudang, decimal Total, string Status, string Catatan);

/// <summary>
/// Menyimpan pesanan pembelian ke database legacy, meniru <c>SIMPAN</c> di frmPesanBeli.vb, lihat docs/input-pesanan-beli.md.
/// Pesanan tidak menggerakkan stok maupun jurnal. Syarat bayar dan nota di <see cref="PurchaseDraft"/> tidak dipakai.
/// </summary>
public sealed class LegacyMySqlPurchaseOrderWriter(string connectionString)
{
    private const string ChangedByOther = "Pesanan ini sudah diubah user lain; buka ulang lalu ulangi.";
    private sealed record Line(PurchaseDraftItem Draft, string Name, bool Taxed, decimal QtyK, decimal Gross);

    /// <summary>Usulan nomor "PB/yy/MM/000001" seperti TokoPro desktop; user boleh menggantinya.</summary>
    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "PB/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbpesanbeli WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<PurchaseOrderRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT h.NoForm, h.TglForm, IFNULL(c.Nama,'') Pemasok, IFNULL(h.KodeGudang,'') Gudang,
              h.TotalNET, IFNULL(h.Status,'') Status, IFNULL(h.Catatan,'') Catatan
            FROM tbpesanbeli h LEFT JOIN tbpemasok c ON c.Kode=h.KodePemasok
            WHERE h.TglForm BETWEEN @dari AND @sampai ORDER BY h.TglForm DESC, h.NoForm DESC
            """, new() { ["dari"] = from.Date, ["sampai"] = to.Date });
        return rows.Select(r => new PurchaseOrderRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Pemasok"]), Text(r["Gudang"]),
            Number(r["TotalNET"]), Text(r["Status"]) switch { "A" => "Terbuka", "U" => "Sebagian", "P" => "Selesai", "C" => "Ditutup", var x => x }, Text(r["Catatan"]))).ToList();
    }

    /// <summary>Membaca pesanan untuk diubah atau dihapus; ditolak kalau tidak boleh.</summary>
    public async Task<StoredPurchaseOrder> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows("SELECT KodeBarang, Qty, Satuan, HargaSatuan, Diskon, DiskonRp, bPajak, DiskonRp2 FROM tbpesanbeli_item WHERE NoForm=@noForm ORDER BY NoItem");
        var draft = new PurchaseDraft(
            noForm, Date(header["TglForm"]), Text(header["KodePemasok"]), Text(header["KodeGudang"]), null, Optional(header["KodePajak"]),
            Number(header["TotalDiskon2"]), "", Text(header["Catatan"]),
            items.Select(i => new PurchaseDraftItem(Text(i["KodeBarang"]), Number(i["Qty"]), Text(i["Satuan"]), Number(i["HargaSatuan"]),
                Number(i["DiskonRp"]), Flag(i["bPajak"]), Diskon: Text(i["Diskon"]), DiskonJumlah: Number(i["DiskonRp2"]))).ToList());
        return new StoredPurchaseOrder(draft, versi);
    }

    public async Task<PurchaseTotals> PreviewAsync(PurchaseDraft draft, string? versi = null, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        return await RunAsync(work, draft, "", "", save: false, versi);
    }

    public Task<PurchaseTotals> SaveAsync(PurchaseDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task<PurchaseTotals> UpdateAsync(PurchaseDraft draft, string versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    private async Task<PurchaseTotals> WriteAsync(PurchaseDraft draft, string userId, string workstation, string? versi, CancellationToken cancellationToken)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            var totals = await RunAsync(work, draft, userId, workstation, save: true, versi);
            await work.CommitAsync();
            return totals;
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    public async Task DeleteAsync(string noForm, string versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        await RequireRightAsync(work, userId, "HakHapus", header);
        var date = Date(header["TglForm"]);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, await LegacyMySqlSalesWriter.ReadCompanyAsync(work), date);
        var log = $"{await SummaryAsync(work, header)}";
        await work.Run("DELETE FROM tbpesanbeli WHERE NoForm=@noForm");
        // Versi negatif menandai pesanan yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('PB', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    /// <summary>
    /// Pesanan yang sudah diproses atau ditutup ditolak seperti di TokoPro lama. Pesanan yang memakai fitur
    /// di luar layar ini juga ditolak, supaya isinya tidak hilang saat disimpan ulang.
    /// </summary>
    private static async Task<(Dictionary<string, object> Header, string Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbpesanbeli WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Pesanan tidak ditemukan.");
        foreach (var (sql, used) in new[]
        {
            ("SELECT NoForm FROM tbfakturbeli_item WHERE PB_Terproses=@noForm LIMIT 1", "Faktur Pembelian"),
            ("SELECT NoForm FROM tbterimabarang_item WHERE PB_Terproses=@noForm LIMIT 1", "Terima Barang"),
            ("SELECT NoForm FROM tbdp WHERE PB_NoForm=@noForm LIMIT 1", "Uang Muka"),
        })
        {
            if (await work.Row(sql) is { } row) throw new PurchaseRejectedException($"Pesanan sudah dipakai {used} {Text(row["NoForm"])}.");
        }

        Require(Text(header["Status"]) == "A" && !Flag(header["bClosed"]), "Pesanan sudah ditutup atau selesai.");
        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        Require(Text(header["KodeMU"]) == Text(company["KodeMU"]) && !Flag(header["bInclusive"]) && Text(header["Diskon2"]) == ""
            && Text(header["NoPrefix"]) == "" && await work.Row("""
                SELECT NoItem FROM tbpesanbeli_item WHERE NoForm=@noForm AND (IFNULL(CatatanItem,'')<>'' OR IFNULL(bClosedByUser,'0')='1' OR IFNULL(QtyTerprosesK,0)<>0 OR IFNULL(KodeInput,KodeBarang)<>KodeBarang) LIMIT 1
                """) is null,
            "Pesanan ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var content = await work.Rows("SELECT NoItem, KodeBarang, Qty, Satuan, HargaSatuan, Diskon, DiskonRp, bPajak, DiskonRp2 FROM tbpesanbeli_item WHERE NoForm=@noForm ORDER BY NoItem");
        content.Insert(0, header);
        var text = string.Join("\n", content.Select(row => string.Join("|", row.Values.Select(Text))));
        return (header, Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(text))));
    }

    private static async Task RequireRightAsync(Work work, string userId, string column, Dictionary<string, object> header)
    {
        var user = await work.Row($"SELECT IFNULL({column},'') Hak, IFNULL(HakAkses,'') Akses FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId })
            ?? throw new PurchaseRejectedException("User tidak ditemukan.");
        Require(Text(user["Hak"]).Contains("|PB|"), "User ini tidak berhak mengubah atau menghapus pesanan beli.");
        var locked = Number(header["bCetak"]) > 0 || await work.Row("SELECT NoFormPB FROM tbperiksa WHERE NoFormPB=@noForm LIMIT 1") is not null;
        Require(!locked || Text(user["Akses"]).Contains("|LL_UBAHCETAK|"),
            "Pesanan sudah dicetak atau diperiksa; user ini tidak berhak mengubah atau menghapusnya.");
    }

    private async Task<PurchaseTotals> RunAsync(Work work, PurchaseDraft draft, string userId, string workstation, bool save, string? versi)
    {
        var edit = versi is not null;
        Dictionary<string, object>? old = null;
        var beforeLog = "";
        if (edit)
        {
            var (before, stored) = await ReadEditableAsync(work);
            Require(stored == versi, ChangedByOther);
            if (save) await RequireRightAsync(work, userId, "HakUbah", before);
            old = before;
            beforeLog = $"{draft.NoForm} [{Day(Date(before["TglForm"]))}]|{await SummaryAsync(work, before)}";
        }

        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        var settings = Text(company["SettingLain"]);
        var date = draft.TglForm.Date;
        Require(!string.IsNullOrWhiteSpace(draft.NoForm), "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        Require(draft.Diskon >= 0, "Diskon tidak boleh minus.");
        if (old is not null) await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(old["TglForm"]));
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
        Require(edit || await work.Row("SELECT NoForm FROM tbpesanbeli WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");

        var supplier = await work.Row("SELECT KodeJasaKirim, bNonAktif FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = draft.KodePemasok })
            ?? throw new PurchaseRejectedException("Pemasok belum diisi.");
        Require(edit || !Flag(supplier["bNonAktif"]), "Pemasok ini sudah non-aktif.");
        var warehouse = await work.Row("SELECT Alamat, Telp FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = draft.KodeGudang })
            ?? throw new PurchaseRejectedException("Gudang belum diisi.");

        var (percentText, percent, factor) = ("", 0m, 1m);
        if (draft.KodePajak is not null)
        {
            var tax = await work.Row("SELECT PersenPajak, FaktorNilaiLain FROM tbpajak WHERE Kode=@kode", new() { ["kode"] = draft.KodePajak })
                ?? throw new PurchaseRejectedException("Kode pajak tidak ditemukan.");
            percentText = Text(tax["PersenPajak"]);
            Require(decimal.TryParse(percentText, NumberStyles.Number, CultureInfo.InvariantCulture, out percent), "Pajak bertingkat belum didukung.");
            factor = Number(tax["FaktorNilaiLain"]);
        }

        var lines = new List<Line>();
        foreach (var input in draft.Items)
        {
            var text = (input.Diskon ?? "").Trim().Replace('.', ',');
            var percentDiscount = text == "" ? 0 : LegacyMySqlSalesWriter.DiscountAmount(input.HargaSatuan, text);
            var item = input with { Diskon = text, DiskonRp = percentDiscount != 0 ? percentDiscount : input.DiskonRp };
            var row = await work.Row(
                "SELECT Nama, KodeTipeBarang, bPajakBeli, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3 FROM tbbarang WHERE Kode=@kode",
                new() { ["kode"] = item.KodeBarang })
                ?? throw new PurchaseRejectedException($"Barang '{item.KodeBarang}' tidak ditemukan.");
            var name = Text(row["Nama"]);
            var type = Text(row["KodeTipeBarang"]);
            Require(type is "BRG" or "NON" or "JAS", $"Tipe barang '{type}' belum didukung.");
            Require(item.Qty > 0, "Qty belum diisi.");
            Require(item.HargaSatuan >= 0 && item.DiskonRp >= 0 && item.DiskonRp <= item.HargaSatuan, "Harga atau diskon salah.");
            var units = new[] { Text(row["Satuan1"]), Text(row["Satuan2"]), Text(row["Satuan3"]), Text(row["Satuan4"]) };
            var unit = Array.FindIndex(units, u => u != "" && u.Equals(item.Satuan, StringComparison.OrdinalIgnoreCase));
            Require(unit >= 0, $"Satuan salah untuk '{name}'.");
            decimal[] factors = [Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1];
            Require(item.DiskonJumlah >= 0 && item.DiskonJumlah <= item.Qty * (item.HargaSatuan - item.DiskonRp), $"Diskon jumlah '{name}' melebihi jumlah barisnya.");
            var taxed = draft.KodePajak is not null && (item.Pajak ?? Flag(row["bPajakBeli"]));
            lines.Add(new Line(item, name, taxed, item.Qty * (factors[unit] == 0 ? 1 : factors[unit]), item.Qty * (item.HargaSatuan - item.DiskonRp)));
        }

        Require(lines.All(l => l.Taxed) || lines.All(l => !l.Taxed), "Campuran barang kena dan tidak kena pajak belum didukung.");

        var subTotal = lines.Sum(l => l.Gross - l.Draft.DiskonJumlah);
        Require(draft.Diskon <= subTotal, "Total Nett tidak boleh minus.");
        var afterDiscount = subTotal - draft.Diskon;
        var anyTaxed = lines[0].Taxed;
        var dpp = draft.KodePajak is null ? 0 : anyTaxed ? Math.Round(afterDiscount * factor) : Math.Round(afterDiscount);
        var taxTotal = anyTaxed ? Money(afterDiscount * percent * factor / 100) : 0;
        var totals = new PurchaseTotals(subTotal, draft.Diskon, dpp, taxTotal, afterDiscount + taxTotal, lines.Select(l => l.Gross).ToList(), lines.Select(l => l.Draft.DiskonRp).ToList());
        if (!save) return totals;

        // Alamat kirim mengikuti gudang, jasa kirim mengikuti pemasok; saat ubah tanpa ganti, isian lama dipertahankan.
        var address = old is not null && Text(old["KodeGudang"]) == draft.KodeGudang
            ? Text(old["AlamatTujuan"])
            : $"{Text(warehouse["Alamat"])}, Telp.{Text(warehouse["Telp"])}";
        var courier = Text((old is not null && Text(old["KodePemasok"]) == draft.KodePemasok ? old : supplier)["KodeJasaKirim"]);
        var header = new Dictionary<string, object?>(work.Parameters)
        {
            ["tgl"] = date, ["pemasok"] = draft.KodePemasok, ["gudang"] = draft.KodeGudang, ["alamat"] = address,
            ["jasa"] = courier == "" ? null : courier,
            ["mataUang"] = company["KodeMU"], ["sub"] = subTotal, ["diskon"] = draft.Diskon, ["pajak"] = draft.KodePajak,
            ["persen"] = percentText, ["dpp"] = dpp, ["totalPajak"] = taxTotal, ["total"] = totals.Total, ["catatan"] = draft.Catatan,
        };
        if (!edit) await work.Run("INSERT INTO tbpesanbeli (NoForm, TglForm, Status, bCetak) VALUES (@noForm, @tgl, 'A', '0')", header);
        await work.Run("""
            UPDATE tbpesanbeli SET TglForm=@tgl, NoPrefix='', KodePemasok=@pemasok, KodeGudang=@gudang, AlamatTujuan=@alamat,
              KodeJasaKirim=@jasa, KodeMU=@mataUang, KursMU=1, KursInfo='', SubTotal=@sub, Diskon2='', TotalDiskon2=@diskon,
              KodePajak=@pajak, PersenPajak=@persen, bInclusive='0', DPP=@dpp, TotalPajak=@totalPajak, TotalNET=@total,
              TotalJenis='', TotalQty='', Catatan=@catatan, bClosed='0', Status='A'
            WHERE NoForm=@noForm
            """, header);
        await work.Run("DELETE FROM tbpesanbeli_item WHERE NoForm=@noForm");

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var gross = line.Gross - line.Draft.DiskonJumlah;
            var cost = subTotal == 0 ? gross : gross - gross * (draft.Diskon / subTotal);
            var net = Money(line.Taxed ? cost * (100 + percent * factor) / 100 : cost);
            await work.Run("""
                INSERT INTO tbpesanbeli_item (NoForm, NoItem, KodeBarang, KodeInput, NamaBarang, Qty, Satuan, HargaSatuan, Diskon, DiskonRp, bPajak,
                  JumlahHarga, DiskonRp2, JumlahHargaNET, NETDiskonItem, NETDiskonFaktur, bClosed, bClosedByUser, QtyK, HargaSatuanK,
                  QtyTerprosesK, CatatanItem, KodeAset)
                VALUES (@noForm, @no, @barang, @barang, @nama, @qty, @satuan, @harga, @diskon, @diskonRp, @kena,
                  @jumlah, @diskonJumlah, @net, 0, 0, '0', '0', @qtyK, @hargaK, 0, '', NULL)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["barang"] = line.Draft.KodeBarang, ["nama"] = line.Name, ["qty"] = line.Draft.Qty,
                    ["satuan"] = line.Draft.Satuan, ["harga"] = line.Draft.HargaSatuan, ["diskon"] = line.Draft.Diskon, ["diskonJumlah"] = line.Draft.DiskonJumlah,
                    ["diskonRp"] = line.Draft.DiskonRp, ["kena"] = line.Taxed ? "1" : "0", ["jumlah"] = line.Gross, ["net"] = net,
                    ["qtyK"] = line.QtyK, ["hargaK"] = Money(net / line.QtyK),
                });
        }

        await work.Run("""
            UPDATE tbpesanbeli SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbpesanbeli_item AS tbitem WHERE tbitem.NoForm=@noForm GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbpesanbeli_item AS tbitem WHERE tbitem.NoForm=@noForm)
            WHERE NoForm=@noForm
            """);
        await work.Run("""
            UPDATE tbpesanbeli AS tbt, tbpesanbeli_item AS tbitem
            SET tbitem.NETDiskonItem=(tbitem.DiskonRp*tbitem.Qty)+tbitem.DiskonRp2,
                tbitem.NETDiskonFaktur=IF(tbt.SubTotal=0,0,(tbitem.JumlahHarga-tbitem.DiskonRp2)*tbt.TotalDiskon2/tbt.SubTotal)
            WHERE tbt.NoForm=@noForm AND tbt.NoForm=tbitem.NoForm
            """);
        if (edit)
        {
            // Ubah membatalkan status sudah diperiksa.
            await work.Run("DELETE FROM tblog WHERE TipeLog='PERIKSA' AND TipeForm='PB' AND NoForm=@noForm");
            await work.Run("DELETE FROM tbperiksa WHERE NoFormPB=@noForm");
        }

        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('PB', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var saved = await work.Row("SELECT KodePemasok, TotalNET, TotalQty, TotalJenis FROM tbpesanbeli WHERE NoForm=@noForm");
        var summary = await SummaryAsync(work, saved!);
        if (edit) await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
        else await LogAsync(work, userId, workstation, "BARU", date, summary, "");
        return totals;
    }

    /// <summary>"Nama pemasok|total|qty (n jenis)" seperti yang dicatat TokoPro.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> header)
    {
        var supplier = await work.Row("SELECT Nama FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = Text(header["KodePemasok"]) });
        var total = Number(header["TotalNET"]).ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"));
        return $"{(supplier is null ? "" : Text(supplier["Nama"]))}|{total}|{Text(header["TotalQty"])} ({Text(header["TotalJenis"])} jenis)";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Pesanan Pembelian', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;
    private static bool Flag(object value) => Text(value) is "1" or "True";
    private static string? Optional(object value) => Text(value) is { Length: > 0 } text ? text : null;
    private static decimal Money(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}
