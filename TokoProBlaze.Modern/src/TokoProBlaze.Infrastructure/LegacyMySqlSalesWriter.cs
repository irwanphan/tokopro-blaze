using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record SalesDraftItem(
    string KodeBarang, decimal Qty, string Satuan, decimal HargaSatuan, string Diskon = "", decimal DiskonRp = 0, bool? Pajak = null, string? Pesanan = null, int PesananItem = 0,
    string? Pengiriman = null, int PengirimanItem = 0, string? KodeGudang = null, string? Konsinyasi = null, int KonsinyasiItem = 0, decimal DiskonJumlah = 0, string NoPacking = "");

/// <summary>Faktur jual kredit mata uang utama: dikirim bersama faktur, atau dari pengiriman barang.</summary>
public sealed record SalesDraft(
    string NoForm, DateTime TglForm, string KodePelanggan, string KodeSalesman, string KodeGudang, string? KodeSyaratBayar,
    string? KodePajak, string? KodeJasaKirim, decimal Diskon, string Catatan, List<SalesDraftItem> Items, bool Promo = false, string NoPO = "", bool KirimNanti = false,
    List<SalesCharge>? Biaya = null);

/// <param name="DiskonBaris">Diskon tiap baris sesudah promo.</param>
public sealed record SalesTotals(
    decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total, List<decimal> Jumlah, string? Peringatan,
    bool PerluPassword, List<string> DiskonBaris, List<SalesBonus> Bonus, string DiskonPromo, List<decimal> Potongan, decimal Biaya = 0);

/// <summary>Barang gratis dari promo; dihitung ulang setiap kali disimpan.</summary>
public sealed record SalesBonus(string KodeBarang, string Nama, decimal Qty, string Satuan, string Promo);

public sealed record StoredSales(SalesDraft Draft, int Versi);

/// <summary>
/// Menyimpan faktur jual ke database legacy, meniru <c>SIMPAN</c> di frmFakturJual.vb, lihat docs/input-faktur-jual.md.
/// </summary>
public sealed class LegacyMySqlSalesWriter(string connectionString)
{
    private sealed record Line(SalesDraftItem Draft, string Name, bool Stock, bool Taxed, decimal QtyK, decimal DiskonRp, decimal Gross, string OrderNo, PromoLine Promo);

    public async Task<SalesTotals> PreviewAsync(SalesDraft draft, int? versi = null, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        return await RunAsync(work, draft, "", "", null, save: false, versi);
    }

    /// <param name="approver">User yang sudah diverifikasi berhak melewati peringatan jatuh tempo.</param>
    public Task<SalesTotals> SaveAsync(SalesDraft draft, string userId, string workstation, string? approver, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, approver, null, cancellationToken);

    public Task<SalesTotals> UpdateAsync(SalesDraft draft, int versi, string userId, string workstation, string? approver, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, approver, versi, cancellationToken);

    private async Task<SalesTotals> WriteAsync(SalesDraft draft, string userId, string workstation, string? approver, int? versi, CancellationToken cancellationToken)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            var totals = await RunAsync(work, draft, userId, workstation, approver, save: true, versi);
            await work.CommitAsync();
            return totals;
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    /// <summary>Membaca faktur untuk diubah atau dihapus; ditolak kalau tidak boleh.</summary>
    public async Task<StoredSales> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        // Diskon faktur dari promo disimpan sebagai persen, dan dihitung ulang saat disimpan.
        var promoDiscount = Text(header["Diskon2"]);
        var items = await work.Rows(
            "SELECT KodeBarang, Qty, Satuan, HargaSatuan, Diskon, DiskonRp, bPajak, PJ_Terproses, PJ_NoItem, KB_Terproses, KB_NoItem, DiscPromo, KodeGudang, KN_Terproses, KN_NoItem, DiskonRp2, NoPacking FROM tbfakturjual_item WHERE NoForm=@noForm AND IFNULL(TingkatPromo,'')<>'2' ORDER BY NoItem");
        var draft = new SalesDraft(
            noForm, Convert.ToDateTime(header["TglForm"], CultureInfo.InvariantCulture), Text(header["KodePelanggan"]), Text(header["KodeSalesman"]),
            Text(header["KodeGudang"]), Optional(header["KodeSB"]), Optional(header["KodePajak"]), Optional(header["KodeJasaKirim"]),
            promoDiscount == "" ? Number(header["TotalDiskon2"]) : 0, Text(header["Catatan"]),
            items.Select(i => new SalesDraftItem(Text(i["KodeBarang"]), Number(i["Qty"]), Text(i["Satuan"]), Number(i["HargaSatuan"]),
                LegacySalesPromo.Strip(Text(i["Diskon"]), Text(i["DiscPromo"])), Number(i["DiskonRp"]), Flag(i["bPajak"]), Optional(i["PJ_Terproses"]), (int)Number(i["PJ_NoItem"]),
                Optional(i["KB_Terproses"]), (int)Number(i["KB_NoItem"]), Text(i["KodeGudang"]), Optional(i["KN_Terproses"]), (int)Number(i["KN_NoItem"]), Number(i["DiskonRp2"]), Text(i["NoPacking"]))).ToList(),
            Flag(header["bPromosi"]), NoPO: (await SalesExtras.ReadAsync(work)).NoPO ? Text(header["MemprosesPO"]) : "",
            KirimNanti: Text(header["TipeKirim"]) == "L", Biaya: await ReadChargesAsync(work));
        await RequireSamePromoAsync(work, draft, promoDiscount);
        return new StoredSales(draft, versi);
    }

    /// <summary>
    /// Baris bonus dan diskon faktur promo dihitung ulang saat disimpan. Kalau hasilnya beda dengan yang tersimpan
    /// (mis. diketik manual di TokoPro lama), faktur tidak boleh diubah di sini.
    /// </summary>
    private static async Task RequireSamePromoAsync(Work work, SalesDraft draft, string storedDiscount)
    {
        var stored = (await work.Rows("SELECT KodeBarang, Qty, Satuan FROM tbfakturjual_item WHERE NoForm=@noForm AND TingkatPromo='2'"))
            .Select(r => BonusKey(Text(r["KodeBarang"]), Number(r["Qty"]), Text(r["Satuan"]))).Order().ToList();
        var expected = new List<string>();
        var discount = "";
        if (draft.Promo)
        {
            var customer = await ReadCustomerAsync(work, draft.KodePelanggan);
            var promos = await ReadPromoLinesAsync(work, draft);
            var (_, percent, factor) = await ReadTaxAsync(work, draft.KodePajak);
            var result = await LegacySalesPromo.ApplyAsync(work, customer, draft, promos, LineNet(draft, promos, percent, factor));
            discount = result.DiskonFaktur;
            foreach (var bonus in result.Bonus)
            {
                var item = await ReadBonusItemAsync(work, bonus, draft.KodePelanggan);
                expected.Add(BonusKey(bonus.Barang, bonus.Qty, item.Unit));
            }
        }

        Require(stored.SequenceEqual(expected.Order()) && storedDiscount == discount,
            "Bonus atau diskon faktur ini berbeda dengan hitungan promo; ubah lewat TokoPro lama.");
    }

    private static async Task<List<SalesCharge>> ReadChargesAsync(Work work) =>
        (await work.Rows("SELECT KodeAkun, Jumlah, Catatan, KodePajak, PersenPajak FROM tbfjbiaya WHERE NoForm=@noForm"))
        .Select(r => new SalesCharge(Text(r["KodeAkun"]), Number(r["Jumlah"]), Text(r["Catatan"]), Optional(r["KodePajak"]), Text(r["PersenPajak"])))
        .ToList();

    private static string BonusKey(string code, decimal qty, string unit) =>
        $"{code}|{qty.ToString("0.######", CultureInfo.InvariantCulture)}|{unit}".ToUpperInvariant();

    private static async Task<Dictionary<string, object>> ReadCustomerAsync(Work work, string code) =>
        await work.Row(
            "SELECT Nama, Alamat, Kota, NoHP, NPWP, NIK, KodeTipePelanggan, KodeAreaPelanggan, KodeRutePelanggan, Add1, Add2, Add3, Add4, Add5 FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = code })
        ?? throw new PurchaseRejectedException("Pelanggan tidak ditemukan.");

    private static async Task<List<PromoLine>> ReadPromoLinesAsync(Work work, SalesDraft draft)
    {
        var promos = new List<PromoLine>();
        foreach (var item in draft.Items)
        {
            var info = await work.Row(
                "SELECT Kode, Nama, KodeTipeBarang, KodeDivisi, KodeMerk, KodeGrup, KodePemasok, Add1, Add2, Add3, Add4, Add5, Satuan2, bPajakJual FROM tbbarang WHERE Kode=@kode",
                new() { ["kode"] = item.KodeBarang })
                ?? throw new PurchaseRejectedException($"Barang '{item.KodeBarang}' tidak ditemukan.");
            promos.Add(new PromoLine
            {
                Barang = item.KodeBarang, Item = info, Qty = item.Qty, Gross = item.Qty * item.HargaSatuan,
                Harga = item.HargaSatuan, DiskonRp = item.DiskonRp, Kena = draft.KodePajak is not null && (item.Pajak ?? Flag(info["bPajakJual"])),
                // TokoPro lama menulis desimal diskon dengan koma.
                Diskon = item.Diskon.Trim().Replace('.', ','),
            });
        }

        return promos;
    }

    private static async Task<(string Text, decimal Percent, decimal Factor)> ReadTaxAsync(Work work, string? code)
    {
        if (code is null) return ("", 0, 1);
        var tax = await work.Row("SELECT PersenPajak, FaktorNilaiLain FROM tbpajak WHERE Kode=@kode", new() { ["kode"] = code })
            ?? throw new PurchaseRejectedException("Kode pajak tidak ditemukan.");
        var text = Text(tax["PersenPajak"]);
        Require(decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var percent), "Pajak bertingkat belum didukung.");
        return (text, percent, Number(tax["FaktorNilaiLain"]));
    }

    /// <summary>Nilai sesudah diskon faktur: persen dari promo, atau bagian dari nominal yang diisi.</summary>
    private static decimal AfterInvoiceDiscount(decimal gross, decimal subTotal, decimal amount, string percent) =>
        percent != "" ? gross - DiscountAmount(gross, percent)
        : subTotal == 0 ? gross : gross - gross * (amount / subTotal);

    /// <summary>Nilai bersih satu baris (JumlahHargaNET) dengan diskon yang berlaku saat dipanggil.</summary>
    private static Func<PromoLine, string, decimal> LineNet(SalesDraft draft, List<PromoLine> lines, decimal percent, decimal factor)
    {
        decimal Gross(PromoLine l) => l.Qty * (l.Harga - (l.Diskon != "" ? DiscountAmount(l.Harga, l.Diskon) : l.DiskonRp));
        return (line, invoiceDiscount) =>
        {
            var cost = AfterInvoiceDiscount(Gross(line), lines.Sum(Gross), draft.Diskon, invoiceDiscount);
            return line.Kena ? cost * (100 + percent * factor) / 100 : cost;
        };
    }

    /// <summary>Barang bonus dengan harga dari daftar harga pelanggan (didiskon 100%).</summary>
    private static async Task<(string Name, string Unit, decimal Factor, decimal Price, bool Taxed)> ReadBonusItemAsync(Work work, PromoBonus bonus, string customer)
    {
        var values = new Dictionary<string, object?> { ["barang"] = bonus.Barang, ["pelanggan"] = customer };
        var row = await work.Row(
            "SELECT b.Nama, b.KodeTipeBarang, b.bPajakJual, b.bSerialNumber, b.Satuan1, b.Satuan2, b.Satuan3, b.Satuan4, b.QtyBagi1, b.QtyBagi2, b.QtyBagi3, " +
            "h.HargaSatuan1-h.DiskonRp_Jual1 Harga1, h.HargaSatuan2-h.DiskonRp_Jual2 Harga2, h.HargaSatuan3-h.DiskonRp_Jual3 Harga3, h.HargaSatuan4-h.DiskonRp_Jual4 Harga4 " +
            "FROM tbbarang b, tbhargajual h, tbpelanggan p WHERE b.Kode=@barang AND h.KodeBarang=b.Kode AND h.KodeHargaJual=p.KodeHargaJual AND p.Kode=@pelanggan", values)
            ?? throw new PurchaseRejectedException($"Barang bonus '{bonus.Barang}' belum punya harga jual untuk pelanggan ini.");
        Require(Text(row["KodeTipeBarang"]) == "BRG" && !Flag(row["bSerialNumber"]), $"Barang bonus '{bonus.Barang}' belum didukung.");

        var units = new[] { Text(row["Satuan1"]), Text(row["Satuan2"]), Text(row["Satuan3"]), Text(row["Satuan4"]) };
        var wanted = bonus.Satuan switch
        {
            "Satuan 1" => units[0], "Satuan 2" => units[1], "Satuan 3" => units[2], "Satuan 4" => units[3],
            "Satuan Terkecil" => units.LastOrDefault(u => u != "") ?? "",
            _ => bonus.Satuan,
        };
        var unit = Array.FindIndex(units, u => u != "" && u.Equals(wanted, StringComparison.OrdinalIgnoreCase));
        Require(unit >= 0, $"Satuan barang bonus '{bonus.Barang}' salah.");
        decimal[] factors = [Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1];
        return (Text(row["Nama"]), units[unit], factors[unit] == 0 ? 1 : factors[unit], Number(row[$"Harga{unit + 1}"]), Flag(row["bPajakJual"]));
    }

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        await RequireRightAsync(work, userId, "HakHapus", header);
        var company = await ReadCompanyAsync(work);
        var date = Convert.ToDateTime(header["TglForm"], CultureInfo.InvariantCulture).Date;
        await RequireOpenPeriodAsync(work, company, date);

        var items = await work.Row(
            "SELECT CONCAT('<item>',GROUP_CONCAT(CONCAT(KodeBarang,'=',Qty+'',' ',Satuan) SEPARATOR ';'),'</item>') item FROM tbfakturjual_item WHERE NoForm=@noForm ORDER BY NoItem");
        var log = $"{await SummaryAsync(work, header)}|{Text(items!["item"])}";

        await RemoveItemsAsync(work, company);
        await work.Run("UPDATE tbkirimbarang SET FJ_Pemroses=NULL WHERE FJ_Pemroses=@noForm");
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('FJ/',@noForm)");
        await work.Run("DELETE FROM tbfakturjual WHERE NoForm=@noForm AND TipeForm='FJ'");
        await work.Run("DELETE FROM tbfakturpajak WHERE NoForm=@noForm AND TipeForm='FJ'");
        await work.Run("DELETE FROM tbtukarpoin WHERE NoFormFJ=@noForm");
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        // Versi negatif menandai faktur yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('FJ', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private const string ChangedByOther = "Faktur ini sudah diubah user lain. Buka ulang lalu ulangi.";

    /// <summary>
    /// Faktur yang sudah dipakai transaksi lain ditolak seperti di TokoPro lama. Faktur yang memakai
    /// fitur di luar layar ini juga ditolak, supaya isinya tidak hilang saat disimpan ulang.
    /// </summary>
    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbfakturjual WHERE NoForm=@noForm AND TipeForm='FJ' FOR UPDATE")
            ?? throw new PurchaseRejectedException("Faktur tidak ditemukan.");

        foreach (var (sql, used) in new[]
        {
            ("SELECT NoForm FROM tbkirimbarang_item WHERE FJ_Terproses=@noForm LIMIT 1", "Kirim Barang"),
            ("SELECT NoForm FROM tbtagihjual_item WHERE NoFaktur=@noForm AND TipeForm='FJ' LIMIT 1", "Daftar Penagihan"),
            ("SELECT NoForm FROM tbreturjual WHERE FJ_Teretur=@noForm LIMIT 1", "Retur Penjualan"),
            ("SELECT NoForm FROM tblunasjual_item WHERE TipeForm='FJ' AND NoFaktur=@noForm LIMIT 1", "Pelunasan Piutang"),
            ("SELECT NoForm FROM tbfakturjual WHERE CN_NoFJ=@noForm AND TipeForm='CN' LIMIT 1", "Credit Note"),
            ("SELECT NoFormUseOverpay NoForm FROM tbfakturjual WHERE NoForm=@noForm AND IFNULL(NoFormUseOverpay,'')<>''", "pemakaian lebih bayar"),
        })
        {
            if (await work.Row(sql) is { } row)
            {
                throw new PurchaseRejectedException($"Faktur sudah dipakai {used} {Text(row["NoForm"])}.");
            }
        }

        var company = await ReadCompanyAsync(work);
        var fromDelivery = Text(header["TipeKirim"]) == "A" && Text(header["TipePilih"]) == "KB";
        var consigned = Text(header["TipeKirim"]) == "A" && Text(header["TipePilih"]) == "KN";
        var plain = (fromDelivery || consigned || Text(header["TipeKirim"]) is "I" or "L" && Text(header["TipePilih"]) is "" or "PJ" && Text(header["MemprosesKB"]) == "")
            && Text(header["KodeMU"]) == Text(company["KodeMU"])
            && !Flag(header["bPiutangAwal"]) && !Flag(header["bInclusive"])
            && (Text(header["Diskon2"]) == "" || Flag(header["bPromosi"]))
            && (consigned || Text(header["MemprosesKN"]) == "")
            && new[] { "NoPrefix", "SJ_NoForm" }.All(column => Text(header[column]) == "")
            && new[] { "JumlahVia1", "JumlahVia2", "JumlahSaldo", "JumlahOverpay" }.All(column => Number(header[column]) == 0);
        Require(plain && await work.Row("""
            SELECT NoItem FROM tbfakturjual_item WHERE NoForm=@noForm AND (IFNULL(TingkatPromo,'') NOT IN ('','1','2') OR (IFNULL(TingkatPromo,'')<>'2' AND IFNULL(KetPromo,'')<>'') OR IFNULL(KodePaket,'')<>''
              OR IFNULL(HargaSales,0)<>0 OR IFNULL(CatatanItem,'')<>'' OR (IFNULL(TingkatPromo,'')='2' AND IFNULL(NoPacking,'')<>'')
              OR IFNULL(KodeInput,KodeBarang)<>KodeBarang OR (KB_Terproses IS NOT NULL)<>(SELECT IFNULL(TipePilih,'')='KB' FROM tbfakturjual WHERE NoForm=@noForm) OR (IFNULL(KN_Terproses,'')<>'')<>(SELECT IFNULL(TipePilih,'')='KN' FROM tbfakturjual WHERE NoForm=@noForm)
              OR ((SELECT IFNULL(bGudangPerItem,0) FROM tbumum LIMIT 1)=0 AND KodeGudang<>(SELECT KodeGudang FROM tbfakturjual WHERE NoForm=@noForm))) LIMIT 1
            """) is null,
            "Faktur ini memakai fitur yang belum didukung (mis. promo diskon gabungan); ubah atau hapus lewat TokoPro lama.");

        // Total biaya di kepala faktur harus sama dengan rinciannya, supaya tidak hilang saat disimpan ulang.
        Require(Number(header["BiayaKirim"]) == (await ReadChargesAsync(work)).Sum(c => c.Jumlah),
            "Biaya faktur ini tidak punya rincian yang cocok; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='FJ' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    /// <summary>Hak ubah/hapus faktur jual; faktur yang sudah dicetak butuh LL_UBAHCETAK.</summary>
    private static async Task RequireRightAsync(Work work, string userId, string column, Dictionary<string, object> header)
    {
        var user = await work.Row($"SELECT IFNULL({column},'') Hak, IFNULL(HakAkses,'') Akses FROM tbuser WHERE IDUser=@user", new() { ["user"] = userId })
            ?? throw new PurchaseRejectedException("User tidak ditemukan.");
        Require(Text(user["Hak"]).Contains("|FJ|"), "User ini tidak berhak mengubah atau menghapus faktur jual.");
        var printed = Number(header["bCetak"]) + Number(header["bCetakTB"]) > 0;
        Require(!printed || Text(user["Akses"]).Contains("|LL_UBAHCETAK|"), "Faktur sudah dicetak; user ini tidak berhak mengubah atau menghapusnya.");
    }

    /// <summary>
    /// Faktur dari pengiriman barang: semua barang tiap pengiriman ikut, qty-nya utuh, dan tidak dicampur dengan baris lain.
    /// </summary>
    private static async Task<List<string>> CheckDeliveriesAsync(Work work, SalesDraft draft, DateTime date, bool perItem)
    {
        var numbers = draft.Items.Where(i => i.Pengiriman is not null).Select(i => i.Pengiriman!).Distinct().ToList();
        if (numbers.Count == 0) return numbers;
        Require(draft.Items.All(i => i.Pengiriman is not null && i.Pesanan is null),
            "Faktur dari pengiriman tidak bisa dicampur dengan barang lain.");
        Require(!draft.Promo, "Promo belum didukung untuk faktur dari pengiriman.");
        Require(draft.Items.Select(i => (i.Pengiriman, i.PengirimanItem)).Distinct().Count() == draft.Items.Count, "Baris pengiriman yang sama terisi dua kali.");

        foreach (var number in numbers)
        {
            var values = new Dictionary<string, object?> { ["kirim"] = number, ["faktur"] = draft.NoForm };
            var header = await work.Row("SELECT KodePelanggan, TglForm, KodeGudang, TipePilih, bInclusive, Diskon2 FROM tbkirimbarang WHERE NoForm=@kirim FOR UPDATE", values)
                ?? throw new PurchaseRejectedException($"Pengiriman '{number}' tidak ditemukan.");
            Require(Text(header["KodePelanggan"]) == draft.KodePelanggan, $"Pengiriman '{number}' bukan milik pelanggan ini.");
            Require(Text(header["TipePilih"]) != "FJ" && !Flag(header["bInclusive"]) && Text(header["Diskon2"]) == "",
                $"Pengiriman '{number}' memakai fitur yang belum didukung.");
            Require(Convert.ToDateTime(header["TglForm"], CultureInfo.InvariantCulture).Date <= date, $"Tanggal faktur sebelum tanggal pengiriman '{number}'.");
            Require(perItem || Text(header["KodeGudang"]) == draft.KodeGudang, $"Gudang tidak sama dengan pengiriman '{number}'.");
            Require(await work.Row("SELECT NoForm FROM tbfakturjual_item WHERE KB_Terproses=@kirim AND NoForm<>@faktur LIMIT 1", values) is null,
                $"Pengiriman '{number}' sudah difaktur.");

            var stored = await work.Rows("SELECT NoItem, KodeBarang, Satuan, Qty*(QtyK-QtyReturK)/QtyK Sisa, KodePaket, DiskonRp2, KodeGudang FROM tbkirimbarang_item WHERE NoForm=@kirim AND QtyK>QtyReturK", values);
            var chosen = draft.Items.Where(i => i.Pengiriman == number).ToList();
            Require(!perItem || stored.All(row => chosen.All(i => i.PengirimanItem != (int)Number(row["NoItem"]) || i.KodeGudang == Text(row["KodeGudang"]))),
                $"Gudang barang harus sama dengan pengiriman '{number}'. Ambil ulang barangnya.");
            Require(stored.Count == chosen.Count && stored.All(row =>
                    Text(row["KodePaket"]) == "" && chosen.Any(i => i.PengirimanItem == (int)Number(row["NoItem"])
                        && i.KodeBarang == Text(row["KodeBarang"]) && i.Satuan == Text(row["Satuan"]) && i.Qty == Number(row["Sisa"]))),
                $"Barang pengiriman '{number}' harus difaktur semuanya dengan qty utuh. Ambil ulang barangnya.");
        }

        return numbers;
    }

    internal static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work)
    {
        var company = await work.Row("SELECT SettingLain, KodeMU, dtStartingPeriod, KodeGudang, PindahDB_Dari, iTransaksi_BilaOverlimitPiutang, bOverlimitCekBG, bJual_HarusInputSalesman FROM tbumum LIMIT 1")
            ?? throw new PurchaseRejectedException("Data perusahaan (tbumum) kosong.");
        var settings = Text(company["SettingLain"]);
        foreach (var unsupported in new[] { "Approval", "|bPakaiCabang|", "|Proyek|", "|PAKAIQTYB|", "|bDPPPPNDesimal|", "|HargaSatuanOrientasiSatuan1|", "|OVRDU" })
        {
            Require(!settings.Contains(unsupported, StringComparison.OrdinalIgnoreCase),
                $"Pengaturan {unsupported.Trim('|')} belum didukung; simpan lewat TokoPro lama.");
        }

        return company;
    }

    internal static async Task RequireOpenPeriodAsync(Work work, Dictionary<string, object> company, DateTime date)
    {
        Require(date >= Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture).Date, "Tanggal faktur sebelum awal periode.");
        Require(await work.Row("SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1' AND ThnBln>=@bulan LIMIT 1",
                new() { ["bulan"] = date.ToString("yyyyMM", CultureInfo.InvariantCulture) }) is null,
            "Periode tanggal faktur sudah tutup buku.");
        await TransactionPeriod.RequireAsync(work, date);
    }

    /// <summary>Membatalkan baris faktur: stok kembali dan pesanannya dihitung ulang.</summary>
    private static async Task RemoveItemsAsync(Work work, Dictionary<string, object> company)
    {
        var orderLines = (await work.Rows("SELECT PJ_Terproses, PJ_NoItem FROM tbfakturjual_item WHERE NoForm=@noForm AND PJ_Terproses IS NOT NULL"))
            .Select(r => (Text(r["PJ_Terproses"]), (int)Number(r["PJ_NoItem"])))
            .Distinct().ToList();
        var consignmentLines = await ConsignmentFlow.ReadLinesAsync(work, "tbfakturjual_item");
        Require(orderLines.Count == 0 || Text(company["PindahDB_Dari"]) == "",
            "Database hasil pindah periode belum didukung untuk pesanan; pakai TokoPro lama.");
        // QtyT dan QtyR bernilai minus, jadi dikurangkan.
        await work.Run("""
            UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbfakturjual_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
            SET tbqty.Qty=tbqty.Qty-t1.QtyT, tbqty.QtyReady=tbqty.QtyReady-t1.QtyR
            WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
            """);
        await work.Run("DELETE FROM tbfakturjual_item WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbfjbiaya WHERE NoForm=@noForm");
        await RefreshOrdersAsync(work, orderLines, company["dtStartingPeriod"]);
        await ConsignmentFlow.RefreshAsync(work, consignmentLines, returned: false);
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
            VALUES (@user, @komputer, 'Faktur Penjualan', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static bool Flag(object value) => Text(value) is "1" or "True";
    private static string? Optional(object value) => Text(value) is { Length: > 0 } text ? text : null;
    private static decimal Money(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }

    /// <summary>Potongan per satuan dari diskon bertingkat, mis. "20" atau "20+5".</summary>
    internal static decimal DiscountAmount(decimal price, string discount)
    {
        var net = price;
        foreach (var part in discount.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            Require(decimal.TryParse(part.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var percent) && percent <= 100,
                $"Diskon '{discount}' salah. Isi persen, mis. 20 atau 20+5.");
            net = net * (100 - percent) / 100;
        }

        // TokoPro lama membulatkan harga sesudah diskon, jadi potongan yang pas ,5 turun.
        return price - Money(net);
    }

    private async Task<SalesTotals> RunAsync(Work work, SalesDraft draft, string userId, string workstation, string? approver, bool save, int? versi)
    {
        // Ubah = batalkan baris lama lalu simpan ulang, dalam satu transaksi (pratinjau tidak di-commit).
        var edit = versi is not null;
        Dictionary<string, object>? before = null;
        var beforeLog = "";
        var beforeDate = DateTime.MinValue;
        if (edit)
        {
            (before, var stored) = await ReadEditableAsync(work);
            Require(stored == versi, ChangedByOther);
            if (save) await RequireRightAsync(work, userId, "HakUbah", before);
            beforeDate = Convert.ToDateTime(before["TglForm"], CultureInfo.InvariantCulture).Date;
            beforeLog = $"{draft.NoForm} [{beforeDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}]|{await SummaryAsync(work, before)}";
        }

        var company = await ReadCompanyAsync(work);
        var settings = Text(company["SettingLain"]);
        if (edit)
        {
            await RequireOpenPeriodAsync(work, company, beforeDate);
            await RemoveItemsAsync(work, company);
            await work.Run("UPDATE tbkirimbarang SET FJ_Pemroses=NULL WHERE FJ_Pemroses=@noForm");
        }

        var date = draft.TglForm.Date;
        Require(!string.IsNullOrWhiteSpace(draft.NoForm), "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        Require(draft.Diskon >= 0, "Diskon tidak boleh minus.");
        await RequireOpenPeriodAsync(work, company, date);
        Require(edit || await work.Row("SELECT NoForm FROM tbfakturjual WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");

        var customer = await ReadCustomerAsync(work, draft.KodePelanggan);
        Require(!settings.Contains("PenjualanHarusAdaNPWPNIK") || Text(customer["NPWP"]) != "" || Text(customer["NIK"]) != "",
            "Pelanggan belum punya NPWP atau NIK.");
        Require(!settings.Contains("REQALAMATPELANGGAN") || Text(customer["Alamat"]) != "", "Alamat pelanggan belum diisi.");
        Require(await work.Row("SELECT Kode FROM tbsalesman WHERE Kode=@kode", new() { ["kode"] = draft.KodeSalesman }) is not null, "Salesman belum dipilih.");
        Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = draft.KodeGudang }) is not null, "Gudang tidak ditemukan.");
        if (draft.KodeSyaratBayar is not null)
        {
            Require(await work.Row("SELECT Kode FROM tbsyaratbayar WHERE Kode=@kode", new() { ["kode"] = draft.KodeSyaratBayar }) is not null,
                "Syarat bayar tidak ditemukan.");
        }

        var (percentText, percent, factor) = await ReadTaxAsync(work, draft.KodePajak);
        var perItem = await LegacyMySqlItemWarehouse.ReadAsync(work);
        // Tanpa "Gudang Per Item", semua baris ikut gudang faktur.
        string Warehouse(SalesDraftItem item) => perItem && !string.IsNullOrEmpty(item.KodeGudang) ? item.KodeGudang : draft.KodeGudang;
        foreach (var code in draft.Items.Select(Warehouse).Distinct())
        {
            Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = code }) is not null, $"Gudang '{code}' tidak ditemukan.");
        }

        var deliveries = await CheckDeliveriesAsync(work, draft, date, perItem);
        Require(!draft.KirimNanti || deliveries.Count == 0, "Faktur dari pengiriman tidak bisa dikirim nanti.");
        Require(!draft.KirimNanti || !settings.Contains("|FJLTidakKurangiQtyReady|"), "Pengaturan FJLTidakKurangiQtyReady belum didukung.");

        var consigned = draft.Items.Any(i => i.Konsinyasi is not null);
        Require(!consigned || draft.Items.All(i => i.Konsinyasi is not null && i.Pesanan is null && i.Pengiriman is null),
            "Faktur dari konsinyasi tidak bisa dicampur dengan barang lain.");
        Require(!consigned || !draft.Promo && !draft.KirimNanti, "Faktur dari konsinyasi tidak bisa memakai promo atau dikirim nanti.");
        Require(!consigned || draft.Items.Select(i => (i.Konsinyasi, i.KonsinyasiItem)).Distinct().Count() == draft.Items.Count,
            "Baris konsinyasi yang sama terisi dua kali.");

        var promos = await ReadPromoLinesAsync(work, draft);
        var (bonuses, promoDiscount) = draft.Promo
            ? await LegacySalesPromo.ApplyAsync(work, customer, draft, promos, LineNet(draft, promos, percent, factor))
            : new PromoResult([], "");

        var lines = new List<Line>();
        foreach (var (item, promo) in draft.Items.Zip(promos))
        {
            var row = await work.Row(
                "SELECT Nama, KodeTipeBarang, bPajakJual, bSerialNumber, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3 FROM tbbarang WHERE Kode=@kode",
                new() { ["kode"] = item.KodeBarang })
                ?? throw new PurchaseRejectedException($"Barang '{item.KodeBarang}' tidak ditemukan.");
            var name = Text(row["Nama"]);
            var type = Text(row["KodeTipeBarang"]);
            Require(type is "BRG" or "NON" or "JAS", $"Tipe barang '{type}' belum didukung.");
            Require(!Flag(row["bSerialNumber"]), $"'{name}' memakai nomor seri; belum didukung.");
            Require(item.Qty > 0, "Qty belum diisi.");
            Require(item.HargaSatuan >= 0 && item.DiskonRp >= 0, "Harga atau diskon salah.");

            var units = new[] { Text(row["Satuan1"]), Text(row["Satuan2"]), Text(row["Satuan3"]), Text(row["Satuan4"]) };
            var unit = Array.FindIndex(units, u => u != "" && u.Equals(item.Satuan, StringComparison.OrdinalIgnoreCase));
            Require(unit >= 0, $"Satuan salah untuk '{name}'.");
            decimal[] factors = [Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1];
            var qtyK = item.Qty * (factors[unit] == 0 ? 1 : factors[unit]);

            // Seperti TokoPro lama: diskon persen menimpa diskon harga, kecuali hasil persennya nol.
            var discount = promo.Diskon != "" ? DiscountAmount(item.HargaSatuan, promo.Diskon) : item.DiskonRp;
            if (discount == 0) discount = item.DiskonRp;
            Require(discount <= item.HargaSatuan, "Diskon melebihi harga.");
            Require(item.DiskonJumlah >= 0 && item.DiskonJumlah <= item.Qty * (item.HargaSatuan - discount), $"Diskon jumlah '{name}' melebihi jumlah barisnya.");
            Require(!draft.Promo || item.DiskonJumlah == 0, "Diskon jumlah belum bisa dipakai bersama promo.");
            var orderNo = "";
            if (item.Pesanan is not null)
            {
                Require(Text(company["PindahDB_Dari"]) == "", "Database hasil pindah periode belum didukung untuk pesanan; simpan lewat TokoPro lama.");
                var order = await work.Row("""
                    SELECT h.KodePelanggan, h.Status, h.bInclusive, h.Diskon2, h.NoPO, i.KodeBarang, i.QtyK, i.QtyTerprosesK, i.bClosed, i.KodePaket, i.DiskonRp2
                    FROM tbpesanjual h JOIN tbpesanjual_item i ON i.NoForm=h.NoForm WHERE h.NoForm=@pesanan AND i.NoItem=@baris
                    """, new() { ["pesanan"] = item.Pesanan, ["baris"] = item.PesananItem })
                    ?? throw new PurchaseRejectedException($"Baris pesanan {item.Pesanan} tidak ditemukan.");
                Require(Text(order["KodePelanggan"]) == draft.KodePelanggan, $"Pesanan {item.Pesanan} bukan milik pelanggan ini.");
                Require(Text(order["Status"]) is "A" or "U" && !Flag(order["bClosed"]), $"Pesanan {item.Pesanan} sudah ditutup atau selesai.");
                Require(Text(order["KodeBarang"]) == item.KodeBarang, $"Barang tidak sama dengan pesanan {item.Pesanan}.");
                Require(!Flag(order["bInclusive"]) && Text(order["Diskon2"]) == "" && Text(order["KodePaket"]) == "",
                    $"Pesanan {item.Pesanan} memakai fitur yang belum didukung.");
                var taken = draft.Items.Where(i => i.Pesanan == item.Pesanan && i.PesananItem == item.PesananItem).Sum(i => i.Qty);
                var factorK = factors[unit] == 0 ? 1 : factors[unit];
                Require(taken * factorK <= Number(order["QtyK"]) - Number(order["QtyTerprosesK"]), $"Qty '{name}' melebihi sisa pesanan {item.Pesanan}.");
                orderNo = Text(order["NoPO"]) is { Length: > 0 } po ? po : item.Pesanan;
            }

            if (item.Konsinyasi is not null)
            {
                var source = await ConsignmentFlow.RequireAsync(work, false, draft.KodePelanggan, date, item.Konsinyasi, item.KonsinyasiItem,
                    item.KodeBarang, item.Satuan, item.Qty, draft.NoForm);
                Require(Text(source["KodeGudang"]) == Warehouse(item), $"Gudang '{name}' harus sama dengan konsinyasi {item.Konsinyasi} ({Text(source["KodeGudang"])}).");
                qtyK = Number(source["Ambil"]);
            }

            var taxed = draft.KodePajak is not null && (item.Pajak ?? Flag(row["bPajakJual"]));
            // Stok barang dari pengiriman sudah berkurang saat dikirim.
            lines.Add(new Line(item, name, type == "BRG" && item.Pengiriman is null, taxed, qtyK, discount, item.Qty * (item.HargaSatuan - discount), orderNo, promo));
        }

        Require(lines.All(l => l.Taxed) || lines.All(l => !l.Taxed), "Campuran barang kena dan tidak kena pajak belum didukung.");

        // Baris bonus menyusul baris barang: harga penuh didiskon 100%, jadi tidak menambah total tetapi mengurangi stok.
        var paid = lines.Count;
        var free = new List<SalesBonus>();
        foreach (var bonus in bonuses)
        {
            var item = await ReadBonusItemAsync(work, bonus, draft.KodePelanggan);
            var promo = new PromoLine
            {
                Barang = bonus.Barang, Item = new Dictionary<string, object>(), Qty = bonus.Qty, Gross = 0,
                Diskon = "100", KodePromo = bonus.KodePromo, TingkatPromo = "2", KetPromo = bonus.KetPromo,
            };
            lines.Add(new Line(new SalesDraftItem(bonus.Barang, bonus.Qty, item.Unit, item.Price), "BONUS: " + item.Name,
                true, item.Taxed, bonus.Qty * item.Factor, item.Price, 0, "", promo));
            free.Add(new SalesBonus(bonus.Barang, item.Name, bonus.Qty, item.Unit, bonus.KodePromo.TrimStart('#')));
        }

        // Stok tidak dibiarkan minus, apa pun pengaturan TokoPro.
        foreach (var group in lines.Where(l => l.Stock && l.Draft.Konsinyasi is null).GroupBy(l => (l.Draft.KodeBarang, Gudang: Warehouse(l.Draft))))
        {
            var stock = await work.Row("SELECT IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = group.Key.KodeBarang, ["gudang"] = group.Key.Gudang });
            var ready = Number(stock!["QtyReady"]);
            // Dengan ProteksiPJ, baris yang tidak diambil dari pesanan tidak boleh memakai stok yang sudah dipesan.
            var ordered = 0m;
            if (settings.Contains("|ProteksiPJ|") && group.Any(l => l.Draft.Pesanan is null))
            {
                var waiting = await work.Row("""
                    SELECT IFNULL(SUM(i.QtyK-i.QtyTerprosesK),0) N FROM tbpesanjual t, tbpesanjual_item i
                    WHERE t.NoForm=i.NoForm AND t.bClosed='0' AND i.bClosed='0' AND i.QtyK>i.QtyTerprosesK AND i.KodeBarang=@barang
                      AND t.Status<>'' AND t.Status<>'M'
                    """, new() { ["barang"] = group.Key.KodeBarang });
                ordered = Number(waiting!["N"]);
            }

            Require(group.Sum(l => l.QtyK) <= ready - ordered,
                $"Stok '{group.First().Name}'{(perItem ? $" di {group.Key.Gudang}" : "")} tidak cukup (tersedia {ready:0.##}{(ordered > 0 ? $", sudah dipesan {ordered:0.##}" : "")}).");
        }

        // Diskon jumlah dipotong sesudah JumlahHarga; SubTotal dan pembagian diskon faktur memakai nilai sesudahnya.
        var subTotal = lines.Sum(l => l.Gross - l.Draft.DiskonJumlah);
        // Diskon faktur dari promo menggantikan nominal yang diisi, seperti di TokoPro lama.
        var discountTotal = promoDiscount != "" ? DiscountAmount(subTotal, promoDiscount) : draft.Diskon;
        Require(discountTotal <= subTotal, "Total Nett tidak boleh minus.");
        var afterDiscount = subTotal - discountTotal;
        var anyTaxed = lines[0].Taxed;
        var dpp = draft.KodePajak is null ? 0 : anyTaxed ? Math.Round(afterDiscount * factor) : Math.Round(afterDiscount);
        var taxTotal = anyTaxed ? Money(afterDiscount * percent * factor / 100) : 0;
        // Baris kosong diabaikan; biaya menambah total sesudah pajak, seperti di TokoPro lama.
        var charges = (draft.Biaya ?? []).Where(c => c.KodeAkun != "" || c.Jumlah != 0).ToList();
        foreach (var charge in charges)
        {
            Require(charge.KodeAkun != "", "Akun Biaya-biaya belum diisi.");
            Require(await work.Row("SELECT Kode FROM tbakun WHERE Kode=@kode AND bMaster='0'", new() { ["kode"] = charge.KodeAkun }) is not null,
                $"Akun biaya '{charge.KodeAkun}' tidak ditemukan.");
        }
        var chargeTotal = charges.Sum(c => c.Jumlah);
        var total = afterDiscount + taxTotal + chargeTotal;
        Require(total >= 0, "Total Nett tidak boleh minus.");
        var extras = await SalesExtras.ReadAsync(work);

        // Seperti TokoPro lama: saat ubah, persetujuan hanya diminta lagi kalau jatuh tempo, pelanggan, atau totalnya berubah.
        var termDays = draft.KodeSyaratBayar is null ? 0 : (int)Number((await work.Row("SELECT HariJT FROM tbsyaratbayar WHERE Kode=@kode",
            new() { ["kode"] = draft.KodeSyaratBayar }))!["HariJT"]);
        var sameCustomer = before is not null && Text(before["KodePelanggan"]) == draft.KodePelanggan;
        var sameDue = sameCustomer && before!["JatuhTempo"] is not DBNull
            && Convert.ToDateTime(before["JatuhTempo"], CultureInfo.InvariantCulture).Date == date.AddDays(termDays);
        var sameTotal = sameCustomer && Number(before!["TotalNET"]) == total;

        var warnings = new List<string>();
        var approvals = 0;
        void Warn(string? message, string mode)
        {
            if (message is null || mode == "3") return;
            if (mode == "4") throw new PurchaseRejectedException(message);
            warnings.Add(message);
            if (mode == "2") approvals++;
        }

        if (!sameDue) Warn(await OverdueWarningAsync(work, draft.KodePelanggan, date, draft.NoForm), Setting(settings, "BilaOverduePiutang"));
        if (!sameTotal) Warn(await OverLimitWarningAsync(work, company, settings, draft.KodePelanggan, draft.NoForm, total), Text(company["iTransaksi_BilaOverlimitPiutang"]));

        var warning = warnings.Count == 0 ? null : string.Join(" | ", warnings);
        var totals = new SalesTotals(subTotal, discountTotal, dpp, taxTotal, total, lines.Take(paid).Select(l => l.Gross).ToList(), warning,
            approvals > 0, lines.Take(paid).Select(l => l.Promo.Diskon).ToList(), free, promoDiscount, lines.Take(paid).Select(l => l.DiskonRp).ToList(), chargeTotal);
        if (!save) return totals;

        Require(approvals == 0 || approver is not null, "Perlu password user yang berhak (faktur jatuh tempo atau limit piutang).");

        var address = before is not null && Text(before["KodePelanggan"]) == draft.KodePelanggan
            ? Text(before["AlamatTujuan"])
            : string.Join("\r\n", Text(customer["Alamat"]), Text(customer["Kota"]), " / " + Text(customer["NoHP"]));
        var header = new Dictionary<string, object?>(work.Parameters)
        {
            ["tgl"] = date, ["sb"] = draft.KodeSyaratBayar, ["pelanggan"] = draft.KodePelanggan, ["alamat"] = address,
            ["sales"] = draft.KodeSalesman, ["gudang"] = draft.KodeGudang,
            ["jasa"] = string.IsNullOrEmpty(draft.KodeJasaKirim) ? null : draft.KodeJasaKirim,
            ["mataUang"] = company["KodeMU"], ["sub"] = subTotal, ["diskon"] = discountTotal, ["diskon2"] = promoDiscount, ["pajak"] = draft.KodePajak,
            ["persen"] = percentText, ["dpp"] = dpp, ["totalPajak"] = taxTotal, ["total"] = total, ["catatan"] = draft.Catatan, ["promo"] = draft.Promo ? "1" : "0",
            ["tipePilih"] = consigned ? "KN" : deliveries.Count > 0 ? "KB" : lines.Any(l => l.OrderNo != "") ? "PJ" : "",
            ["tipeKirim"] = consigned || deliveries.Count > 0 ? "A" : draft.KirimNanti ? "L" : "I",
            ["statusKirim"] = draft.KirimNanti ? "A" : "P",
            ["memprosesKb"] = string.Join(" ", deliveries.Select(d => d + ";")),
            ["memprosesKn"] = string.Join(" ", draft.Items.Where(i => i.Konsinyasi is not null).Select(i => i.Konsinyasi + ";").Distinct()),
            // Dengan "Pakai No PO", isian No PO menggantikan daftar nomor pesanan.
            ["po"] = extras.NoPO ? draft.NoPO.Trim() : string.Join(" ", lines.Where(l => l.OrderNo != "").Select(l => l.OrderNo + ";").Distinct()),
            ["biaya"] = chargeTotal,
        };
        if (!edit) await work.Run("INSERT INTO tbfakturjual (NoForm, TglForm, TglKembali, TipeForm, bPiutangAwal, bCetak, bCetakTB, TipeFormUseOverpay, NoFormUseOverpay, bPromosi) VALUES (@noForm, @tgl, NULL, 'FJ', '0', '0', '0', '', '', @promo)", header);
        await work.Run("""
            UPDATE tbfakturjual SET TglForm=@tgl, bPromosi=@promo, NoPrefix='', KodeSB=@sb, KodePelanggan=@pelanggan, AlamatTujuan=@alamat, KodeSalesman=@sales,
              KodeGudang=@gudang, KodeJasaKirim=@jasa, TipeKirim=@tipeKirim, StatusKirim=@statusKirim, KodeMU=@mataUang, KursMU=1, KursInfo='',
              SubTotal=@sub, Diskon2=@diskon2, TotalDiskon2=@diskon, KodePajak=@pajak, PersenPajak=@persen, bInclusive='0',
              DPP=@dpp, TotalPajak=@totalPajak, BiayaKirim=@biaya, TotalNET=@total, TotalJenis='', TotalQty='', Catatan=@catatan,
              TipePilih=@tipePilih, MemprosesPO=@po, MemprosesKB=@memprosesKb, MemprosesKN=@memprosesKn, bLunas='0',
              KodeAkunVia1=NULL, KodeAkunVia2=NULL, KodeAkunSaldo=NULL, JumlahVia1=0, JumlahVia2=0, JumlahSaldo=0, JumlahOverpay=0
            WHERE NoForm=@noForm
            """, header);
        await work.Run("""
            UPDATE tbfakturjual tbt, tbsyaratbayar tbsb
            SET tbt.Termin=tbsb.HariJT, tbt.JatuhTempo=DATE_ADD(tbt.TglForm, INTERVAL tbsb.HariJT DAY),
                tbt.TglDiskonSB=DATE_ADD(tbt.TglForm, INTERVAL tbsb.HariDiskon DAY), tbt.DiskonSB=tbt.TotalNET-fDiskon(tbt.TotalNET,tbsb.Diskon)
            WHERE tbt.KodeSB=tbsb.Kode AND tbt.KodeSB IS NOT NULL AND tbt.NoForm=@noForm
            """);
        await work.Run("UPDATE tbfakturjual tbt SET tbt.Termin=0, tbt.JatuhTempo=tbt.TglForm, tbt.TglDiskonSB=tbt.TglForm, tbt.DiskonSB=0 WHERE tbt.KodeSB IS NULL AND tbt.NoForm=@noForm");

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var cost = AfterInvoiceDiscount(line.Gross - line.Draft.DiskonJumlah, subTotal, discountTotal, promoDiscount);
            var net = Money(line.Taxed ? cost * (100 + percent * factor) / 100 : cost);
            var moved = line.Stock ? -line.QtyK : 0;
            await work.Run("""
                INSERT INTO tbfakturjual_item (NoForm, NoItem, NoPacking, KodePelanggan, KodeGudang, KodeBarang, KodeInput, NamaBarang, Qty, Satuan,
                  HargaSatuan, HargaSales, Diskon, DiskonRp, bPajak, JumlahHarga, DiskonRp2, JumlahHargaNET, HargaJualDPP,
                  NETDiskonItem, NETDiskonFaktur, KodePromo, TingkatPromo, KetPromo, DiscPromo, bClosed, QtyK, HargaSatuanK, QtyTerkirimK,
                  PJ_Terproses, PJ_NoItem, KB_Terproses, KB_NoItem, KN_Terproses, KN_NoItem, CatatanItem, QtyR, QtyT)
                VALUES (@noForm, @no, @packing, @pelanggan, @gudang, @barang, @barang, @nama, @qty, @satuan,
                  @harga, 0, @diskon, @diskonRp, @kena, @jumlah, @diskonJumlah, @net, @dppBaris,
                  0, 0, @kodePromo, @tingkat, @ketPromo, @discPromo, @selesai, @qtyK, @hargaK, @terkirim,
                  @pesanan, @pesananItem, @kirim, @kirimItem, @konsinyasi, @konsinyasiItem, '', @gerak, @gerakFisik)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["packing"] = line.Draft.NoPacking.Trim(), ["pelanggan"] = draft.KodePelanggan, ["gudang"] = Warehouse(line.Draft),
                    ["barang"] = line.Draft.KodeBarang, ["nama"] = line.Name, ["qty"] = line.Draft.Qty, ["satuan"] = line.Draft.Satuan,
                    ["harga"] = line.Draft.HargaSatuan, ["diskon"] = line.Promo.Diskon, ["kodePromo"] = line.Promo.KodePromo, ["tingkat"] = line.Promo.TingkatPromo, ["ketPromo"] = line.Promo.KetPromo, ["discPromo"] = line.Promo.DiscPromo, ["diskonRp"] = line.DiskonRp,
                    ["kena"] = line.Taxed ? "1" : "0", ["jumlah"] = line.Gross, ["diskonJumlah"] = line.Draft.DiskonJumlah, ["net"] = net, ["dppBaris"] = Money(cost),
                    ["qtyK"] = line.QtyK, ["hargaK"] = Money(net / line.QtyK),
                    // Barang konsinyasi sudah keluar dari stok siap jual saat dititipkan; sekarang fisiknya.
                    ["gerak"] = line.Draft.Konsinyasi is null ? moved : 0,
                    // Kirim nanti: stok hanya dipesan (QtyReady); fisiknya berkurang saat dikirim.
                    ["gerakFisik"] = draft.KirimNanti ? 0 : moved,
                    ["konsinyasi"] = line.Draft.Konsinyasi, ["konsinyasiItem"] = line.Draft.Konsinyasi is null ? 0 : line.Draft.KonsinyasiItem, ["selesai"] = draft.KirimNanti ? "0" : "1", ["terkirim"] = draft.KirimNanti ? 0 : line.QtyK,
                    ["pesanan"] = line.Draft.Pesanan, ["pesananItem"] = line.Draft.Pesanan is null ? 0 : line.Draft.PesananItem,
                    ["kirim"] = line.Draft.Pengiriman, ["kirimItem"] = line.Draft.Pengiriman is null ? 0 : line.Draft.PengirimanItem,
                });
        }

        foreach (var charge in charges)
        {
            await work.Run(
                "INSERT INTO tbfjbiaya (NoForm, KodePajak, KodeAkun, Jumlah, PersenPajak, Catatan) VALUES (@noForm, @pajak, @akun, @jumlah, @persen, @catatan)",
                new()
                {
                    ["noForm"] = draft.NoForm, ["pajak"] = string.IsNullOrEmpty(charge.KodePajak) ? null : charge.KodePajak, ["akun"] = charge.KodeAkun,
                    ["jumlah"] = charge.Jumlah, ["persen"] = charge.PersenPajak, ["catatan"] = charge.Catatan,
                });
        }

        foreach (var delivery in deliveries)
        {
            await work.Run("UPDATE tbkirimbarang SET FJ_Pemroses=@noForm WHERE NoForm=@kirim",
                new() { ["noForm"] = draft.NoForm, ["kirim"] = delivery });
        }

        // QtyT dan QtyR bernilai minus, jadi dijumlahkan.
        await work.Run("""
            UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbfakturjual_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
            SET tbqty.Qty=tbqty.Qty+t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+t1.QtyR
            WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
            """);
        await work.Run("UPDATE tbfakturjual SET bLunas=IF(TotalNET-JumlahVia1-JumlahVia2-FJ_JUMLUNAS(NoForm,'')<=0,'1','0') WHERE NoForm=@noForm AND TipeForm='FJ'");
        await work.Run("""
            UPDATE tbfakturjual SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbfakturjual_item AS tbitem WHERE tbitem.NoForm=@noForm GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbfakturjual_item AS tbitem WHERE tbitem.NoForm=@noForm)
            WHERE NoForm=@noForm
            """);
        await work.Run("""
            UPDATE tbfakturjual AS tbt, tbfakturjual_item AS tbitem
            SET tbitem.NETDiskonItem=(tbitem.DiskonRp*tbitem.Qty)+tbitem.DiskonRp2,
                tbitem.NETDiskonFaktur=IF(tbt.SubTotal=0,0,(tbitem.JumlahHarga-tbitem.DiskonRp2)*tbt.TotalDiskon2/tbt.SubTotal)
            WHERE tbt.NoForm=@noForm AND tbt.NoForm=tbitem.NoForm
            """);

        await RefreshOrdersAsync(work, lines.Where(l => l.Draft.Pesanan is not null)
            .Select(l => (l.Draft.Pesanan!, l.Draft.PesananItem)).Distinct().ToList(), company["dtStartingPeriod"]);

        await ConsignmentFlow.RefreshAsync(work, await ConsignmentFlow.ReadLinesAsync(work, "tbfakturjual_item"), returned: false);

        // Faktur kredit tidak dijurnal saat simpan; TokoPro membuatnya saat posting.
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = edit && beforeDate < date ? beforeDate : date });
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('FJ/',@noForm)");
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('FJ', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        for (var n = 0; n < approvals; n++)
        {
            await work.Run(
                "INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir) VALUES (@user, @komputer, '', '', 'PERMIT', CURDATE(), CURTIME(), @awal, '')",
                new() { ["user"] = userId, ["komputer"] = workstation, ["awal"] = $"LAINNYA: Password dari {approver}" });
        }

        var saved = await work.Row("SELECT KodePelanggan, KodeSalesman, TotalNET, TotalQty, TotalJenis FROM tbfakturjual WHERE NoForm=@noForm");
        var summary = await SummaryAsync(work, saved!);
        if (edit)
        {
            var after = $"{draft.NoForm} [{date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}]|{summary}";
            await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, after);
        }
        else
        {
            await LogAsync(work, userId, workstation, "BARU", date, summary, "");
        }

        return totals;
    }

    /// <summary>Qty terpenuhi per baris pesanan (kirim barang + faktur), lalu status pesanannya.</summary>
    private static async Task RefreshOrdersAsync(Work work, List<(string NoForm, int NoItem)> lines, object start)
    {
        foreach (var (order, item) in lines)
        {
            var values = new Dictionary<string, object?> { ["pesanan"] = order, ["baris"] = item, ["mulai"] = start };
            await work.Run("""
                UPDATE tbpesanjual_item SET QtyTerprosesK=
                  (SELECT IFNULL(SUM(i.QtyK),0) FROM tbkirimbarang t, tbkirimbarang_item i WHERE t.NoForm=i.NoForm AND t.TglForm>=@mulai AND i.PJ_Terproses=@pesanan AND i.PJ_NoItem=@baris)+
                  (SELECT IFNULL(SUM(i.QtyK),0) FROM tbfakturjual t, tbfakturjual_item i WHERE t.NoForm=i.NoForm AND t.TglForm>=@mulai AND i.PJ_Terproses=@pesanan AND i.PJ_NoItem=@baris)
                WHERE NoForm=@pesanan AND NoItem=@baris AND KodePaket IS NULL
                """, values);
            await work.Run("UPDATE tbpesanjual_item SET bClosed=IF(QtyTerprosesK>=QtyK,1,0) WHERE NoForm=@pesanan AND NoItem=@baris AND KodePaket IS NULL", values);
        }

        foreach (var order in lines.Select(l => l.NoForm).Distinct())
        {
            await work.Run("""
                UPDATE tbpesanjual SET Status=(SELECT IF(SUM(bClosed)=COUNT(NoItem),'P',IF(SUM(QtyTerprosesK)=0,'A','U')) FROM tbpesanjual_item WHERE NoForm=@pesanan)
                WHERE NoForm=@pesanan AND Status<>'C' AND Status NOT LIKE 'X%'
                """, new() { ["pesanan"] = order });
        }
    }

    /// <summary>Sama dengan CekLimitPiutang: limit dari tblimitpiutang; piutang faktur + aset dikurangi retur.</summary>
    internal static async Task<string?> OverLimitWarningAsync(Work work, Dictionary<string, object> company, string settings, string customer, string noForm, decimal total)
    {
        var values = new Dictionary<string, object?> { ["kode"] = customer, ["mu"] = company["KodeMU"], ["noForm"] = noForm };
        var limit = await work.Row("SELECT LimitPiutang FROM tblimitpiutang WHERE KodePelanggan=@kode AND KodeMU=@mu", values);
        if (limit is null) return null;
        Require(!Setting(settings, "DatabaseTargetDuplikasi").Contains("Limit Piutang"),
            "Cara hitung limit piutang perusahaan ini belum didukung; simpan lewat TokoPro lama.");

        var debt = await work.Row("""
            SELECT IFNULL(SUM(Terutang),0) Piutang FROM (
              (SELECT t.TotalNET-(t.JumlahVia1+t.JumlahVia2)
                 -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) FROM tblunasjual_item i JOIN tblunasjual l ON l.NoForm=i.NoForm WHERE i.NoFaktur=t.NoForm AND i.TipeForm=t.TipeForm) AS Terutang
               FROM tbfakturjual t WHERE t.KodePelanggan=@kode AND t.KodeMU=@mu AND t.TipeForm='FJ' AND t.bLunas='0' AND t.NoForm<>@noForm)
              UNION ALL
              (SELECT t.K_HargaJual-(t.K_JumlahVia1+t.K_JumlahVia2)
                 -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) FROM tblunasjual_item i JOIN tblunasjual l ON l.NoForm=i.NoForm WHERE i.KodeAset=t.Kode AND i.TipeForm='KA') AS Terutang
               FROM tbaset t WHERE t.K_KodePelanggan=@kode AND t.K_KodeMU=@mu AND t.K_bLunas='0' HAVING Terutang>0)
              UNION ALL
              (SELECT -(t.TotalNET-(t.JumlahVia1+t.JumlahVia2))
                 -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) FROM tblunasjual_item i JOIN tblunasjual l ON l.NoForm=i.NoForm WHERE i.NoRetur=t.NoForm AND i.TipeForm='RJ') AS Terutang
               FROM tbreturjual t WHERE t.KodePelanggan=@kode AND t.KodeMU=@mu AND t.bLunas='0'
                 AND t.NoForm NOT IN (SELECT NoFormRJ FROM tbfjcn WHERE tbfjcn.NoFormRJ=t.NoForm) HAVING Terutang<0)
            ) x
            """, values);
        var owed = Number(debt!["Piutang"]);
        var most = Number(limit["LimitPiutang"]);

        var giro = 0m;
        if (Flag(company["bOverlimitCekBG"]))
        {
            var row = await work.Row("""
                SELECT IFNULL(SUM(b.Jumlah),0) Giro, IFNULL(SUM(b.KodeMU<>@mu),0) Asing FROM tbbg b
                WHERE b.bCair='0' AND (
                  (b.TipeFormIN='FJ' AND EXISTS (SELECT 1 FROM tbfakturjual t WHERE t.NoForm=b.NoFormIN AND t.KodePelanggan=@kode))
                  OR (b.TipeFormIN='LJ' AND EXISTS (SELECT 1 FROM tblunasjual t WHERE t.NoForm=b.NoFormIN AND t.KodePelanggan=@kode))
                  OR (b.TipeFormIN='SVJ' AND EXISTS (SELECT 1 FROM tbservispelanggan t WHERE t.NoForm=b.NoFormIN AND t.KodePelanggan=@kode))
                  OR (b.TipeFormIN='KA' AND EXISTS (SELECT 1 FROM tbaset t WHERE t.Kode=b.NoFormIN AND t.K_KodePelanggan=@kode))
                  OR (b.TipeFormIN='DP' AND EXISTS (SELECT 1 FROM tbdp t WHERE t.NoForm=b.NoFormIN AND t.KodePelanggan=@kode)))
                """, values);
            Require(Number(row!["Asing"]) == 0, "Pelanggan punya giro mata uang lain; simpan lewat TokoPro lama.");
            giro = Number(row["Giro"]);
        }

        if (owed + giro + total <= most) return null;
        var id = CultureInfo.GetCultureInfo("id-ID");
        return $"Piutang {customer} sudah overlimit: piutang {owed.ToString("N0", id)} + giro belum cair {giro.ToString("N0", id)} + faktur {total.ToString("N0", id)}, limit {most.ToString("N0", id)}";
    }

    internal static string Setting(string settings, string name) =>
        settings.Split('|').FirstOrDefault(s => s.StartsWith(name + "=", StringComparison.OrdinalIgnoreCase))?.Split('=')[1] ?? "";

    internal static async Task<string?> OverdueWarningAsync(Work work, string customer, DateTime date, string noForm)
    {
        var row = await work.Row("""
            SELECT TRIM(GROUP_CONCAT(CONCAT(t.NoForm,' (',s.HariJT+'','+',DATEDIFF(@tgl,t.JatuhTempo),' hr)') ORDER BY t.JatuhTempo SEPARATOR ' --- ')) Daftar
            FROM tbfakturjual t, tbsyaratbayar s
            WHERE t.bLunas='0' AND t.TipeForm='FJ' AND t.TotalNET>0 AND t.KodePelanggan=@kode AND t.NoForm<>@noForm AND t.JatuhTempo<=@tgl AND t.KodeSB=s.Kode
            """, new() { ["kode"] = customer, ["tgl"] = date, ["noForm"] = noForm });
        var list = row is null ? "" : Text(row["Daftar"]);
        return list == "" ? null : $"{customer} ada faktur jatuh tempo belum lunas: {list}";
    }
}
