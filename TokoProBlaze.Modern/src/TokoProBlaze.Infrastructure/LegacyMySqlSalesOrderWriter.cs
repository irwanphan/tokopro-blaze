using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record SalesOrderTotals(decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total, List<decimal> Jumlah);
public sealed record StoredSalesOrder(SalesDraft Draft, string Versi);
public sealed record SalesOrderRow(string NoForm, DateTime TglForm, string Pelanggan, string Salesman, string NoPO, decimal Total, string Status, string Catatan);

/// <summary>
/// Menyimpan pesanan penjualan ke database legacy, meniru <c>SIMPAN</c> di frmPesanJual.vb, lihat docs/input-pesanan-jual.md.
/// Pesanan tidak menggerakkan stok maupun jurnal. Kolom gudang dan promo di <see cref="SalesDraft"/> tidak dipakai.
/// </summary>
public sealed class LegacyMySqlSalesOrderWriter(string connectionString)
{
    private const string ChangedByOther = "Pesanan ini sudah diubah user lain; buka ulang lalu ulangi.";
    private sealed record Line(SalesDraftItem Draft, string Name, bool Stock, bool Taxed, decimal QtyK, decimal DiskonRp, decimal Gross);

    /// <summary>Usulan nomor "PJ/yy/MM/000001" seperti TokoPro desktop; user boleh menggantinya.</summary>
    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "PJ/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbpesanjual WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<SalesOrderRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT h.NoForm, h.TglForm, IFNULL(c.Nama,'') Pelanggan, IFNULL(h.KodeSalesman,'') Salesman, IFNULL(h.NoPO,'') NoPO,
              h.TotalNET, IFNULL(h.Status,'') Status, IFNULL(h.Catatan,'') Catatan
            FROM tbpesanjual h LEFT JOIN tbpelanggan c ON c.Kode=h.KodePelanggan
            WHERE h.TglForm BETWEEN @dari AND @sampai ORDER BY h.TglForm DESC, h.NoForm DESC
            """, new() { ["dari"] = from.Date, ["sampai"] = to.Date });
        return rows.Select(r => new SalesOrderRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Pelanggan"]), Text(r["Salesman"]), Text(r["NoPO"]),
            Number(r["TotalNET"]), Text(r["Status"]) switch { "A" => "Terbuka", "U" => "Sebagian", "P" => "Selesai", "C" => "Ditutup", var x => x }, Text(r["Catatan"]))).ToList();
    }

    /// <summary>Membaca pesanan untuk diubah atau dihapus; ditolak kalau tidak boleh.</summary>
    public async Task<StoredSalesOrder> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows("SELECT KodeBarang, Qty, Satuan, HargaSatuan, Diskon, DiskonRp, bPajak FROM tbpesanjual_item WHERE NoForm=@noForm ORDER BY NoItem");
        var draft = new SalesDraft(
            noForm, Date(header["TglForm"]), Text(header["KodePelanggan"]), Text(header["KodeSalesman"]), "",
            Optional(header["KodeSB"]), Optional(header["KodePajak"]), Optional(header["KodeJasaKirim"]), Number(header["TotalDiskon2"]), Text(header["Catatan"]),
            items.Select(i => new SalesDraftItem(Text(i["KodeBarang"]), Number(i["Qty"]), Text(i["Satuan"]), Number(i["HargaSatuan"]),
                Text(i["Diskon"]), Number(i["DiskonRp"]), Flag(i["bPajak"]))).ToList(),
            false, Text(header["NoPO"]));
        return new StoredSalesOrder(draft, versi);
    }

    public async Task<SalesOrderTotals> PreviewAsync(SalesDraft draft, string? versi = null, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        return await RunAsync(work, draft, "", "", save: false, versi);
    }

    public Task<SalesOrderTotals> SaveAsync(SalesDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task<SalesOrderTotals> UpdateAsync(SalesDraft draft, string versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    private async Task<SalesOrderTotals> WriteAsync(SalesDraft draft, string userId, string workstation, string? versi, CancellationToken cancellationToken)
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
        var log = $"{noForm} [{Day(date)}]|{await SummaryAsync(work, header)}";
        await work.Run("DELETE FROM tbpesanjual WHERE NoForm=@noForm");
        // Versi negatif menandai pesanan yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('PJ', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    /// <summary>
    /// Pesanan yang sudah diproses atau ditutup ditolak seperti di TokoPro lama. Pesanan yang memakai fitur
    /// di luar layar ini juga ditolak, supaya isinya tidak hilang saat disimpan ulang.
    /// </summary>
    private static async Task<(Dictionary<string, object> Header, string Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbpesanjual WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Pesanan tidak ditemukan.");
        foreach (var (sql, used) in new[]
        {
            ("SELECT NoForm FROM tbfakturjual_item WHERE PJ_Terproses=@noForm LIMIT 1", "Faktur Penjualan"),
            ("SELECT NoForm FROM tbkirimbarang_item WHERE PJ_Terproses=@noForm LIMIT 1", "Kirim Barang"),
            ("SELECT NoForm FROM tbdp WHERE PJ_NoForm=@noForm LIMIT 1", "Uang Muka"),
        })
        {
            if (await work.Row(sql) is { } row) throw new PurchaseRejectedException($"Pesanan sudah dipakai {used} {Text(row["NoForm"])}.");
        }

        Require(Text(header["Status"]) == "A" && !Flag(header["bClosed"]), "Pesanan sudah ditutup atau selesai.");
        var company = await LegacyMySqlSalesWriter.ReadCompanyAsync(work);
        Require(Text(header["KodeMU"]) == Text(company["KodeMU"]) && !Flag(header["bInclusive"]) && Text(header["Diskon2"]) == ""
            && Text(header["NoPrefix"]) == "" && await work.Row("""
                SELECT NoItem FROM tbpesanjual_item WHERE NoForm=@noForm AND (KodePaket IS NOT NULL OR IFNULL(DiskonRp2,0)<>0
                  OR IFNULL(CatatanItem,'')<>'' OR IFNULL(bClosedByUser,'0')='1' OR IFNULL(QtyTerprosesK,0)<>0 OR IFNULL(KodeInput,KodeBarang)<>KodeBarang) LIMIT 1
                """) is null,
            "Pesanan ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var content = await work.Rows("SELECT NoItem, KodeBarang, Qty, Satuan, HargaSatuan, Diskon, DiskonRp, bPajak FROM tbpesanjual_item WHERE NoForm=@noForm ORDER BY NoItem");
        content.Insert(0, header);
        var text = string.Join("\n", content.Select(row => string.Join("|", row.Values.Select(Text))));
        return (header, Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(text))));
    }

    private static async Task RequireRightAsync(Work work, string userId, string column, Dictionary<string, object> header)
    {
        var user = await work.Row($"SELECT IFNULL({column},'') Hak, IFNULL(HakAkses,'') Akses FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId })
            ?? throw new PurchaseRejectedException("User tidak ditemukan.");
        Require(Text(user["Hak"]).Contains("|PJ|"), "User ini tidak berhak mengubah atau menghapus pesanan jual.");
        var locked = Number(header["bCetak"]) > 0 || await work.Row("SELECT NoFormPJ FROM tbperiksa WHERE NoFormPJ=@noForm LIMIT 1") is not null;
        Require(!locked || Text(user["Akses"]).Contains("|LL_UBAHCETAK|"),
            "Pesanan sudah dicetak atau diperiksa; user ini tidak berhak mengubah atau menghapusnya.");
    }

    private async Task<SalesOrderTotals> RunAsync(Work work, SalesDraft draft, string userId, string workstation, bool save, string? versi)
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
        Require(edit || await work.Row("SELECT NoForm FROM tbpesanjual WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");

        var po = string.IsNullOrWhiteSpace(draft.NoPO) ? draft.NoForm : draft.NoPO.Trim();
        Require(await work.Row("SELECT NoForm FROM tbpesanjual WHERE NoPO=@po AND NoForm<>@noForm LIMIT 1", new() { ["po"] = po, ["noForm"] = draft.NoForm }) is null, $"No PO '{po}' sudah ada.");
        var customer = await work.Row("SELECT Alamat, Kota, Telp, NoHP, bNonAktif FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = draft.KodePelanggan })
            ?? throw new PurchaseRejectedException("Pelanggan belum diisi.");
        Require(edit || !Flag(customer["bNonAktif"]), "Pelanggan ini sudah non-aktif.");
        Require(await work.Row("SELECT Kode FROM tbsalesman WHERE Kode=@kode", new() { ["kode"] = draft.KodeSalesman }) is not null, "Salesman belum dipilih.");
        Require(draft.KodeSyaratBayar is null || await work.Row("SELECT Kode FROM tbsyaratbayar WHERE Kode=@kode", new() { ["kode"] = draft.KodeSyaratBayar }) is not null,
            "Syarat bayar tidak ditemukan.");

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
        foreach (var item in draft.Items)
        {
            var row = await work.Row(
                "SELECT Nama, KodeTipeBarang, bPajakJual, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3 FROM tbbarang WHERE Kode=@kode",
                new() { ["kode"] = item.KodeBarang })
                ?? throw new PurchaseRejectedException($"Barang '{item.KodeBarang}' tidak ditemukan.");
            var name = Text(row["Nama"]);
            var type = Text(row["KodeTipeBarang"]);
            Require(type is "BRG" or "NON" or "JAS", $"Tipe barang '{type}' belum didukung.");
            Require(item.Qty > 0, "Qty belum diisi.");
            Require(item.HargaSatuan >= 0 && item.DiskonRp >= 0, "Harga atau diskon salah.");
            var units = new[] { Text(row["Satuan1"]), Text(row["Satuan2"]), Text(row["Satuan3"]), Text(row["Satuan4"]) };
            var unit = Array.FindIndex(units, u => u != "" && u.Equals(item.Satuan, StringComparison.OrdinalIgnoreCase));
            Require(unit >= 0, $"Satuan salah untuk '{name}'.");
            decimal[] factors = [Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1];
            var discount = item.Diskon.Trim() != "" ? DiscountAmount(item.HargaSatuan, item.Diskon) : item.DiskonRp;
            Require(discount <= item.HargaSatuan, "Diskon melebihi harga.");
            var taxed = draft.KodePajak is not null && (item.Pajak ?? Flag(row["bPajakJual"]));
            lines.Add(new Line(item, name, type == "BRG", taxed, item.Qty * (factors[unit] == 0 ? 1 : factors[unit]), discount, item.Qty * (item.HargaSatuan - discount)));
        }

        Require(lines.All(l => l.Taxed) || lines.All(l => !l.Taxed), "Campuran barang kena dan tidak kena pajak belum didukung.");

        // Stok dicek terhadap gudang bawaan. Dengan ProteksiPJ, pesanan lain yang belum terproses ikut mengurangi.
        if (settings.Contains("|PJCekStok|") && Number((await work.Row("SELECT iTransaksi_SaatCekStok N FROM tbumum LIMIT 1"))!["N"]) is 2 or 3)
        {
            foreach (var group in lines.Where(l => l.Stock).GroupBy(l => l.Draft.KodeBarang))
            {
                var values = new Dictionary<string, object?> { ["barang"] = group.Key, ["gudang"] = company["KodeGudang"], ["noForm"] = draft.NoForm };
                var ready = Number((await work.Row("SELECT IFNULL(SUM(QtyReady),0) N FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang", values))!["N"]);
                var ordered = !settings.Contains("|ProteksiPJ|") ? 0 : Number((await work.Row("""
                    SELECT IFNULL(SUM(i.QtyK-i.QtyTerprosesK),0) N FROM tbpesanjual t, tbpesanjual_item i
                    WHERE t.NoForm=i.NoForm AND t.bClosed='0' AND i.bClosed='0' AND i.QtyK>i.QtyTerprosesK AND i.KodeBarang=@barang
                      AND t.Status<>'' AND t.Status<>'M' AND t.NoForm<>@noForm
                    """, values))!["N"]);
                Require(group.Sum(l => l.QtyK) <= ready - ordered,
                    $"Stok '{group.First().Name}' tidak cukup: ready {ready:0.##}, sudah dipesan {ordered:0.##}.");
            }
        }

        var subTotal = lines.Sum(l => l.Gross);
        Require(draft.Diskon <= subTotal, "Total Nett tidak boleh minus.");
        var afterDiscount = subTotal - draft.Diskon;
        var anyTaxed = lines[0].Taxed;
        var dpp = draft.KodePajak is null ? 0 : anyTaxed ? Math.Round(afterDiscount * factor) : Math.Round(afterDiscount);
        var taxTotal = anyTaxed ? Money(afterDiscount * percent * factor / 100) : 0;
        var totals = new SalesOrderTotals(subTotal, draft.Diskon, dpp, taxTotal, afterDiscount + taxTotal, lines.Select(l => l.Gross).ToList());
        if (!save) return totals;

        var phone = Text(customer["Telp"]) + Text(customer["NoHP"]) == "" ? "" : Text(customer["Telp"]) + " / " + Text(customer["NoHP"]);
        var address = old is not null && Text(old["KodePelanggan"]) == draft.KodePelanggan
            ? Text(old["AlamatTujuan"])
            : string.Join("\r\n", Text(customer["Alamat"]), Text(customer["Kota"]), phone).Trim('\r', '\n', ' ');
        var header = new Dictionary<string, object?>(work.Parameters)
        {
            ["tgl"] = date, ["po"] = po, ["sb"] = draft.KodeSyaratBayar, ["pelanggan"] = draft.KodePelanggan, ["alamat"] = address,
            ["sales"] = draft.KodeSalesman, ["jasa"] = string.IsNullOrEmpty(draft.KodeJasaKirim) ? null : draft.KodeJasaKirim,
            ["mataUang"] = company["KodeMU"], ["sub"] = subTotal, ["diskon"] = draft.Diskon, ["pajak"] = draft.KodePajak,
            ["persen"] = percentText, ["dpp"] = dpp, ["totalPajak"] = taxTotal, ["total"] = totals.Total, ["catatan"] = draft.Catatan,
        };
        if (!edit) await work.Run("INSERT INTO tbpesanjual (NoForm, TglForm, Status, bCetak) VALUES (@noForm, @tgl, 'A', '0')", header);
        await work.Run("""
            UPDATE tbpesanjual SET TglForm=@tgl, NoPrefix='', NoPO=@po, KodeSB=@sb, KodePelanggan=@pelanggan, AlamatTujuan=@alamat,
              KodeSalesman=@sales, KodeJasaKirim=@jasa, KodeMU=@mataUang, KursMU=1, KursInfo='', SubTotal=@sub, Diskon2='', TotalDiskon2=@diskon,
              KodePajak=@pajak, PersenPajak=@persen, bInclusive='0', DPP=@dpp, TotalPajak=@totalPajak, TotalNET=@total,
              TotalJenis='', TotalQty='', Catatan=@catatan, bClosed='0', Status='A'
            WHERE NoForm=@noForm
            """, header);
        await work.Run("DELETE FROM tbpesanjual_item WHERE NoForm=@noForm");

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var cost = subTotal == 0 ? line.Gross : line.Gross - line.Gross * (draft.Diskon / subTotal);
            var net = Money(line.Taxed ? cost * (100 + percent * factor) / 100 : cost);
            await work.Run("""
                INSERT INTO tbpesanjual_item (NoForm, NoItem, KodeBarang, KodeInput, NamaBarang, Qty, Satuan, HargaSatuan, Diskon, DiskonRp, bPajak,
                  JumlahHarga, DiskonRp2, JumlahHargaNET, NETDiskonItem, NETDiskonFaktur, bClosed, bClosedByUser, QtyK, HargaSatuanK,
                  QtyTerprosesK, CatatanItem, KodePaket, KodeAset)
                VALUES (@noForm, @no, @barang, @barang, @nama, @qty, @satuan, @harga, @diskon, @diskonRp, @kena,
                  @jumlah, 0, @net, 0, 0, '0', '0', @qtyK, @hargaK, 0, '', NULL, NULL)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["barang"] = line.Draft.KodeBarang, ["nama"] = line.Name, ["qty"] = line.Draft.Qty,
                    ["satuan"] = line.Draft.Satuan, ["harga"] = line.Draft.HargaSatuan, ["diskon"] = line.Draft.Diskon.Trim().Replace('.', ','),
                    ["diskonRp"] = line.DiskonRp, ["kena"] = line.Taxed ? "1" : "0", ["jumlah"] = line.Gross, ["net"] = net,
                    ["qtyK"] = line.QtyK, ["hargaK"] = Money(net / line.QtyK),
                });
        }

        await work.Run("""
            UPDATE tbpesanjual SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbpesanjual_item AS tbitem WHERE tbitem.NoForm=@noForm GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbpesanjual_item AS tbitem WHERE tbitem.NoForm=@noForm)
            WHERE NoForm=@noForm
            """);
        await work.Run("""
            UPDATE tbpesanjual AS tbt, tbpesanjual_item AS tbitem
            SET tbitem.NETDiskonItem=(tbitem.DiskonRp*tbitem.Qty)+tbitem.DiskonRp2,
                tbitem.NETDiskonFaktur=IF(tbt.SubTotal=0,0,(tbitem.JumlahHarga-tbitem.DiskonRp2)*tbt.TotalDiskon2/tbt.SubTotal)
            WHERE tbt.NoForm=@noForm AND tbt.NoForm=tbitem.NoForm
            """);
        if (edit)
        {
            // Ubah membatalkan status sudah diperiksa.
            await work.Run("DELETE FROM tblog WHERE TipeLog='PERIKSA' AND TipeForm='PJ' AND NoForm=@noForm");
            await work.Run("DELETE FROM tbperiksa WHERE NoFormPJ=@noForm");
        }

        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('PJ', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var saved = await work.Row("SELECT KodePelanggan, KodeSalesman, TotalNET, TotalQty, TotalJenis FROM tbpesanjual WHERE NoForm=@noForm");
        var summary = await SummaryAsync(work, saved!);
        if (edit) await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
        else await LogAsync(work, userId, workstation, "BARU", date, summary, "");
        return totals;
    }

    /// <summary>"Nama pelanggan|total|qty (n jenis)|salesman" seperti yang dicatat TokoPro.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> header)
    {
        var customer = await work.Row("SELECT Nama FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = Text(header["KodePelanggan"]) });
        var total = Number(header["TotalNET"]).ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"));
        return $"{(customer is null ? "" : Text(customer["Nama"]))}|{total}|{Text(header["TotalQty"])} ({Text(header["TotalJenis"])} jenis)|{Text(header["KodeSalesman"])}";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Pesanan Penjualan', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    /// <summary>Potongan per satuan dari diskon bertingkat, mis. "20" atau "20+5".</summary>
    private static decimal DiscountAmount(decimal price, string discount)
    {
        var net = price;
        foreach (var part in discount.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            Require(decimal.TryParse(part.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var percent) && percent <= 100,
                $"Diskon '{discount}' salah. Isi persen, mis. 20 atau 20+5.");
            net = net * (100 - percent) / 100;
        }

        return Money(price - net);
    }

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
