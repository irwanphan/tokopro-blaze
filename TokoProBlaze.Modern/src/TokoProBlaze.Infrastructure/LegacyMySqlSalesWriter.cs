using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record SalesDraftItem(
    string KodeBarang, decimal Qty, string Satuan, decimal HargaSatuan, string Diskon = "", decimal DiskonRp = 0, bool? Pajak = null);

/// <summary>Faktur jual baru: kredit, mata uang utama, dikirim bersama faktur, tanpa pesanan dan promo.</summary>
public sealed record SalesDraft(
    string NoForm, DateTime TglForm, string KodePelanggan, string KodeSalesman, string KodeGudang, string? KodeSyaratBayar,
    string? KodePajak, string? KodeJasaKirim, decimal Diskon, string Catatan, List<SalesDraftItem> Items);

/// <summary>Peringatan diisi kalau simpan butuh persetujuan user berhak.</summary>
public sealed record SalesTotals(
    decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total, List<decimal> Jumlah, string? Peringatan);

/// <summary>
/// Menyimpan faktur jual ke database legacy, meniru <c>SIMPAN</c> di frmFakturJual.vb, lihat docs/input-faktur-jual.md.
/// </summary>
public sealed class LegacyMySqlSalesWriter(string connectionString)
{
    private sealed record Line(SalesDraftItem Draft, string Name, bool Stock, bool Taxed, decimal QtyK, decimal DiskonRp, decimal Gross);

    public async Task<SalesTotals> PreviewAsync(SalesDraft draft, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        return await RunAsync(work, draft, "", "", null, save: false);
    }

    /// <param name="approver">User yang sudah diverifikasi berhak melewati peringatan jatuh tempo.</param>
    public async Task<SalesTotals> SaveAsync(SalesDraft draft, string userId, string workstation, string? approver, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            var totals = await RunAsync(work, draft, userId, workstation, approver, save: true);
            await work.CommitAsync();
            return totals;
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static bool Flag(object value) => Text(value) is "1" or "True";
    private static decimal Money(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }

    /// <summary>Potongan per satuan dari diskon bertingkat, mis. "20" atau "20+5".</summary>
    private static decimal DiscountAmount(decimal price, string discount)
    {
        var net = price;
        foreach (var part in discount.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            Require(decimal.TryParse(part, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var percent) && percent <= 100,
                $"Diskon '{discount}' salah. Isi persen, mis. 20 atau 20+5.");
            net = net * (100 - percent) / 100;
        }

        return Money(price - net);
    }

    private async Task<SalesTotals> RunAsync(Work work, SalesDraft draft, string userId, string workstation, string? approver, bool save)
    {
        var company = await work.Row("SELECT SettingLain, KodeMU, dtStartingPeriod, KodeGudang FROM tbumum LIMIT 1")
            ?? throw new PurchaseRejectedException("Data perusahaan (tbumum) kosong.");
        var settings = Text(company["SettingLain"]);
        foreach (var unsupported in new[] { "Approval", "|bPakaiCabang|", "|Proyek|", "|PAKAIQTYB|", "|bDPPPPNDesimal|", "|HargaSatuanOrientasiSatuan1|", "|OVRDU", "|PakaiNoPOManual|" })
        {
            Require(!settings.Contains(unsupported, StringComparison.OrdinalIgnoreCase),
                $"Pengaturan {unsupported.Trim('|')} belum didukung; simpan lewat TokoPro lama.");
        }

        var date = draft.TglForm.Date;
        Require(!string.IsNullOrWhiteSpace(draft.NoForm), "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        Require(draft.Diskon >= 0, "Diskon tidak boleh minus.");
        Require(date >= Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture).Date, "Tanggal faktur sebelum awal periode.");
        Require(await work.Row("SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1' AND ThnBln>=@bulan LIMIT 1",
                new() { ["bulan"] = date.ToString("yyyyMM", CultureInfo.InvariantCulture) }) is null,
            "Periode tanggal faktur sudah tutup buku.");
        Require(await work.Row("SELECT NoForm FROM tbfakturjual WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");

        var customer = await work.Row(
            "SELECT Nama, Alamat, Kota, NoHP, NPWP, NIK, LimitPiutang FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = draft.KodePelanggan })
            ?? throw new PurchaseRejectedException("Pelanggan tidak ditemukan.");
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

        var percent = 0m;
        var factor = 1m;
        var percentText = "";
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

            var discount = item.Diskon.Trim() != "" ? DiscountAmount(item.HargaSatuan, item.Diskon) : item.DiskonRp;
            Require(discount <= item.HargaSatuan, "Diskon melebihi harga.");
            var taxed = draft.KodePajak is not null && (item.Pajak ?? Flag(row["bPajakJual"]));
            lines.Add(new Line(item, name, type == "BRG", taxed, qtyK, discount, item.Qty * (item.HargaSatuan - discount)));
        }

        Require(lines.All(l => l.Taxed) || lines.All(l => !l.Taxed), "Campuran barang kena dan tidak kena pajak belum didukung.");

        // Stok tidak dibiarkan minus, apa pun pengaturan TokoPro.
        foreach (var group in lines.Where(l => l.Stock).GroupBy(l => l.Draft.KodeBarang))
        {
            var stock = await work.Row("SELECT IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = group.Key, ["gudang"] = draft.KodeGudang });
            var ready = Number(stock!["QtyReady"]);
            Require(group.Sum(l => l.QtyK) <= ready, $"Stok '{group.First().Name}' tidak cukup (tersedia {ready:0.##}).");
        }

        var subTotal = lines.Sum(l => l.Gross);
        Require(draft.Diskon <= subTotal, "Total Nett tidak boleh minus.");
        var afterDiscount = subTotal - draft.Diskon;
        var anyTaxed = lines[0].Taxed;
        var dpp = draft.KodePajak is null ? 0 : anyTaxed ? Math.Round(afterDiscount * factor) : Math.Round(afterDiscount);
        var taxTotal = anyTaxed ? Math.Round(afterDiscount * percent * factor / 100) : 0;
        var total = afterDiscount + taxTotal;

        var limit = Number(customer["LimitPiutang"]);
        if (limit > 0)
        {
            var debt = await work.Row(
                "SELECT IFNULL(SUM(TotalNET-JumlahVia1-JumlahVia2-FJ_JUMLUNAS(NoForm,'')),0) Piutang FROM tbfakturjual WHERE KodePelanggan=@kode AND TipeForm='FJ' AND bLunas='0'",
                new() { ["kode"] = draft.KodePelanggan });
            Require(Number(debt!["Piutang"]) + total <= limit, "Melebihi limit piutang pelanggan; belum didukung, simpan lewat TokoPro lama.");
        }

        var warning = await OverdueWarningAsync(work, draft.KodePelanggan, date);
        var mode = Setting(settings, "BilaOverduePiutang");
        if (warning is not null && mode == "4") throw new PurchaseRejectedException(warning);

        var totals = new SalesTotals(subTotal, draft.Diskon, dpp, taxTotal, total, lines.Select(l => l.Gross).ToList(), warning);
        if (!save) return totals;

        Require(warning is null || mode != "2" || approver is not null, "Perlu password user yang berhak karena ada faktur jatuh tempo.");

        var address = string.Join("\r\n", Text(customer["Alamat"]), Text(customer["Kota"]), " / " + Text(customer["NoHP"]));
        var header = new Dictionary<string, object?>(work.Parameters)
        {
            ["tgl"] = date, ["sb"] = draft.KodeSyaratBayar, ["pelanggan"] = draft.KodePelanggan, ["alamat"] = address,
            ["sales"] = draft.KodeSalesman, ["gudang"] = draft.KodeGudang,
            ["jasa"] = string.IsNullOrEmpty(draft.KodeJasaKirim) ? null : draft.KodeJasaKirim,
            ["mataUang"] = company["KodeMU"], ["sub"] = subTotal, ["diskon"] = draft.Diskon, ["pajak"] = draft.KodePajak,
            ["persen"] = percentText, ["dpp"] = dpp, ["totalPajak"] = taxTotal, ["total"] = total, ["catatan"] = draft.Catatan,
        };
        await work.Run("INSERT INTO tbfakturjual (NoForm, TglForm, TglKembali, TipeForm, bPiutangAwal, bCetak, bCetakTB, TipeFormUseOverpay, NoFormUseOverpay, bPromosi) VALUES (@noForm, @tgl, NULL, 'FJ', '0', '0', '0', '', '', '0')", header);
        await work.Run("""
            UPDATE tbfakturjual SET NoPrefix='', KodeSB=@sb, KodePelanggan=@pelanggan, AlamatTujuan=@alamat, KodeSalesman=@sales,
              KodeGudang=@gudang, KodeJasaKirim=@jasa, TipeKirim='I', StatusKirim='P', KodeMU=@mataUang, KursMU=1, KursInfo='',
              SubTotal=@sub, Diskon2='', TotalDiskon2=@diskon, KodePajak=@pajak, PersenPajak=@persen, bInclusive='0',
              DPP=@dpp, TotalPajak=@totalPajak, BiayaKirim=0, TotalNET=@total, TotalJenis='', TotalQty='', Catatan=@catatan,
              TipePilih='', MemprosesPO='', MemprosesKB='', MemprosesKN='', bLunas='0',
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
            var cost = subTotal == 0 ? line.Gross : line.Gross - line.Gross * (draft.Diskon / subTotal);
            var net = Money(line.Taxed ? cost * (100 + percent * factor) / 100 : cost);
            var moved = line.Stock ? -line.QtyK : 0;
            await work.Run("""
                INSERT INTO tbfakturjual_item (NoForm, NoItem, NoPacking, KodePelanggan, KodeGudang, KodeBarang, KodeInput, NamaBarang, Qty, Satuan,
                  HargaSatuan, HargaSales, Diskon, DiskonRp, bPajak, JumlahHarga, DiskonRp2, JumlahHargaNET, HargaJualDPP,
                  NETDiskonItem, NETDiskonFaktur, KodePromo, TingkatPromo, KetPromo, DiscPromo, bClosed, QtyK, HargaSatuanK, QtyTerkirimK,
                  PJ_Terproses, PJ_NoItem, KB_Terproses, KB_NoItem, KN_Terproses, KN_NoItem, CatatanItem, QtyR, QtyT)
                VALUES (@noForm, @no, '', @pelanggan, @gudang, @barang, @barang, @nama, @qty, @satuan,
                  @harga, 0, @diskon, @diskonRp, @kena, @jumlah, 0, @net, @dppBaris,
                  0, 0, '', '', '', '', '1', @qtyK, @hargaK, @qtyK,
                  NULL, 0, NULL, 0, NULL, 0, '', @gerak, @gerak)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["pelanggan"] = draft.KodePelanggan, ["gudang"] = draft.KodeGudang,
                    ["barang"] = line.Draft.KodeBarang, ["nama"] = line.Name, ["qty"] = line.Draft.Qty, ["satuan"] = line.Draft.Satuan,
                    ["harga"] = line.Draft.HargaSatuan, ["diskon"] = line.Draft.Diskon.Trim(), ["diskonRp"] = line.DiskonRp,
                    ["kena"] = line.Taxed ? "1" : "0", ["jumlah"] = line.Gross, ["net"] = net, ["dppBaris"] = Money(cost),
                    ["qtyK"] = line.QtyK, ["hargaK"] = Money(net / line.QtyK), ["gerak"] = moved,
                });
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

        // Faktur kredit tidak dijurnal saat simpan; TokoPro membuatnya saat posting.
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", header);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('FJ/',@noForm)");
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('FJ', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        if (warning is not null && approver is not null)
        {
            await work.Run(
                "INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir) VALUES (@user, @komputer, '', '', 'PERMIT', CURDATE(), CURTIME(), @awal, '')",
                new() { ["user"] = userId, ["komputer"] = workstation, ["awal"] = $"LAINNYA: Password dari {approver}" });
        }

        var saved = await work.Row("SELECT TotalNET, TotalQty, TotalJenis FROM tbfakturjual WHERE NoForm=@noForm");
        var summary = $"{Text(customer["Nama"])}|{Number(saved!["TotalNET"]).ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"))}|{Text(saved["TotalQty"])} ({Text(saved["TotalJenis"])} jenis)|{draft.KodeSalesman}";
        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Faktur Penjualan', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), 'BARU', CURDATE(), CURTIME(), @awal, '')
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = draft.NoForm, ["tanggal"] = date, ["awal"] = summary });

        return totals;
    }

    private static string Setting(string settings, string name) =>
        settings.Split('|').FirstOrDefault(s => s.StartsWith(name + "=", StringComparison.OrdinalIgnoreCase))?.Split('=')[1] ?? "";

    private static async Task<string?> OverdueWarningAsync(Work work, string customer, DateTime date)
    {
        var row = await work.Row("""
            SELECT TRIM(GROUP_CONCAT(CONCAT(t.NoForm,' (',s.HariJT+'','+',DATEDIFF(@tgl,t.JatuhTempo),' hr)') ORDER BY t.JatuhTempo SEPARATOR ' --- ')) Daftar
            FROM tbfakturjual t, tbsyaratbayar s
            WHERE t.bLunas='0' AND t.TipeForm='FJ' AND t.TotalNET>0 AND t.KodePelanggan=@kode AND t.JatuhTempo<=@tgl AND t.KodeSB=s.Kode
            """, new() { ["kode"] = customer, ["tgl"] = date });
        var list = row is null ? "" : Text(row["Daftar"]);
        return list == "" ? null : $"{customer} ada faktur jatuh tempo belum lunas: {list}";
    }
}
