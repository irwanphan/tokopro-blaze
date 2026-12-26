using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record PurchaseDraftItem(
    string KodeBarang, decimal Qty, string Satuan, decimal HargaSatuan, decimal DiskonRp = 0, bool? Pajak = null);

/// <summary>Faktur beli baru, kredit, mata uang utama, diterima dengan faktur.</summary>
public sealed record PurchaseDraft(
    string NoForm, DateTime TglForm, string KodePemasok, string KodeGudang, string? KodeSyaratBayar,
    string? KodePajak, decimal Diskon, string NotaPemasok, string Catatan, List<PurchaseDraftItem> Items);

public sealed record PurchaseTotals(decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total, List<decimal> Jumlah);

/// <summary>Faktur ditolak; pesannya aman ditampilkan ke user. Tidak ada yang tertulis.</summary>
public sealed class PurchaseRejectedException(string message) : Exception(message);

/// <summary>
/// Menyimpan faktur beli ke database legacy, meniru <c>SIMPAN</c> di frmFakturBeli.vb.
/// Semua dalam satu transaksi. Keadaan yang belum dibuktikan sama dengan TokoPro lama ditolak,
/// lihat docs/input-faktur-beli.md.
/// </summary>
public sealed class LegacyMySqlPurchaseWriter(string connectionString)
{
    private sealed record Item(string Name, string Type, bool TaxDefault, string[] Units, decimal[] Factors);
    private sealed record Line(PurchaseDraftItem Draft, Item Item, bool Taxed, decimal QtyK, decimal Gross);

    /// <summary>Pemeriksaan dan hitungan yang sama dengan simpan, tanpa menulis apa pun.</summary>
    public Task<PurchaseTotals> PreviewAsync(PurchaseDraft draft, CancellationToken cancellationToken = default) =>
        RunAsync(draft, "", "", save: false, cancellationToken);

    public async Task<PurchaseTotals> SaveAsync(PurchaseDraft draft, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        try
        {
            return await RunAsync(draft, userId, workstation, save: true, cancellationToken);
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            // Dua user menyimpan nomor yang sama bersamaan.
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    private async Task<PurchaseTotals> RunAsync(PurchaseDraft draft, string userId, string workstation, bool save, CancellationToken cancellationToken)
    {
        var builder = new MySqlConnectionStringBuilder(connectionString) { AllowUserVariables = true };
        await using var connection = new MySqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var parameters = new Dictionary<string, object?> { ["noForm"] = draft.NoForm };

        MySqlCommand Command(string sql, Dictionary<string, object?>? values = null)
        {
            var command = new MySqlCommand(sql, connection, transaction) { CommandTimeout = 300 };
            foreach (var (name, value) in values ?? parameters)
            {
                command.Parameters.AddWithValue("@" + name, value ?? DBNull.Value);
            }
            return command;
        }

        async Task Run(string sql, Dictionary<string, object?>? values = null)
        {
            await using var command = Command(sql, values);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        async Task<Dictionary<string, object>?> Row(string sql, Dictionary<string, object?>? values = null)
        {
            await using var command = Command(sql, values);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) return null;
            return Enumerable.Range(0, reader.FieldCount).ToDictionary(reader.GetName, reader.GetValue, StringComparer.OrdinalIgnoreCase);
        }

        static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        static void Require(bool ok, string message)
        {
            if (!ok) throw new PurchaseRejectedException(message);
        }

        var company = await Row("SELECT SettingLain, KodeMU, dtStartingPeriod, KodeGudang FROM tbumum LIMIT 1")
            ?? throw new PurchaseRejectedException("Data perusahaan (tbumum) kosong.");
        var settings = Text(company["SettingLain"]);
        foreach (var unsupported in new[] { "Approval", "|bPakaiCabang|", "|Proyek|", "|PAKAIQTYB|", "|bDPPPPNDesimal|", "|HPPMinus|", "|HargaFBNolTidakDihitung|" })
        {
            Require(!settings.Contains(unsupported, StringComparison.OrdinalIgnoreCase),
                $"Pengaturan {unsupported.Trim('|')} belum didukung; simpan lewat TokoPro lama.");
        }

        Require(!string.IsNullOrWhiteSpace(draft.NoForm), "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        Require(draft.Diskon >= 0, "Diskon tidak boleh minus.");
        Require(await Row("SELECT NoForm FROM tbfakturbeli WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
        Require(draft.NotaPemasok == "" || await Row(
            "SELECT NoForm FROM tbfakturbeli WHERE NotaPemasok=@nota AND KodePemasok=@pemasok LIMIT 1",
            new() { ["nota"] = draft.NotaPemasok, ["pemasok"] = draft.KodePemasok }) is null,
            $"Nota Pemasok '{draft.NotaPemasok}' sudah ada.");
        var supplier = await Row("SELECT Nama FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = draft.KodePemasok })
            ?? throw new PurchaseRejectedException("Pemasok tidak ditemukan.");
        Require(await Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = draft.KodeGudang }) is not null, "Gudang tidak ditemukan.");
        if (draft.KodeSyaratBayar is not null)
        {
            Require(await Row("SELECT Kode FROM tbsyaratbayar WHERE Kode=@kode", new() { ["kode"] = draft.KodeSyaratBayar }) is not null,
                "Syarat bayar tidak ditemukan.");
        }

        Require(draft.TglForm.Date >= Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture).Date,
            "Tanggal faktur sebelum awal periode.");
        Require(await Row("SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1' AND ThnBln>=@bulan LIMIT 1",
                new() { ["bulan"] = draft.TglForm.ToString("yyyyMM", CultureInfo.InvariantCulture) }) is null,
            "Periode tanggal faktur sudah tutup buku.");

        var percent = 0m;
        var factor = 1m;
        var percentText = "";
        if (draft.KodePajak is not null)
        {
            var tax = await Row("SELECT PersenPajak, FaktorNilaiLain FROM tbpajak WHERE Kode=@kode", new() { ["kode"] = draft.KodePajak })
                ?? throw new PurchaseRejectedException("Kode pajak tidak ditemukan.");
            percentText = Text(tax["PersenPajak"]);
            Require(decimal.TryParse(percentText, NumberStyles.Number, CultureInfo.InvariantCulture, out percent),
                "Pajak bertingkat belum didukung.");
            factor = Number(tax["FaktorNilaiLain"]);
        }

        var lines = new List<Line>();
        foreach (var draftItem in draft.Items)
        {
            var row = await Row(
                "SELECT Nama, KodeTipeBarang, bPajakBeli, bSerialNumber, bTglExpired, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3 FROM tbbarang WHERE Kode=@kode",
                new() { ["kode"] = draftItem.KodeBarang })
                ?? throw new PurchaseRejectedException($"Barang '{draftItem.KodeBarang}' tidak ditemukan.");
            var item = new Item(Text(row["Nama"]), Text(row["KodeTipeBarang"]), Text(row["bPajakBeli"]) is "1" or "True",
                [Text(row["Satuan1"]), Text(row["Satuan2"]), Text(row["Satuan3"]), Text(row["Satuan4"])],
                [Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1]);

            Require(item.Type is "BRG" or "NON" or "JAS", $"Tipe barang '{item.Type}' belum didukung.");
            Require(Text(row["bSerialNumber"]) is not ("1" or "True") && Text(row["bTglExpired"]) is not ("1" or "True"),
                $"'{item.Name}' memakai nomor seri atau tanggal kedaluwarsa; belum didukung.");
            Require(draftItem.Qty > 0, "Qty belum diisi.");
            Require(draftItem.HargaSatuan >= 0 && draftItem.DiskonRp >= 0 && draftItem.DiskonRp <= draftItem.HargaSatuan, "Harga atau diskon salah.");
            var unit = Array.FindIndex(item.Units, u => u != "" && u.Equals(draftItem.Satuan, StringComparison.OrdinalIgnoreCase));
            Require(unit >= 0, $"Satuan salah untuk '{item.Name}'.");
            var qtyK = draftItem.Qty * (item.Factors[unit] == 0 ? 1 : item.Factors[unit]);
            if (item.Type == "BRG")
            {
                Require(await Row("SELECT KodeBarang FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1",
                        new() { ["barang"] = draftItem.KodeBarang, ["gudang"] = draft.KodeGudang }) is not null,
                    $"'{item.Name}' belum terdaftar di gudang ini.");
            }

            var taxed = draft.KodePajak is not null && (draftItem.Pajak ?? item.TaxDefault);
            lines.Add(new Line(draftItem, item, taxed, qtyK, draftItem.Qty * (draftItem.HargaSatuan - draftItem.DiskonRp)));
        }

        // Cara TokoPro menghitung DPP untuk faktur campuran belum punya patokan.
        Require(lines.All(l => l.Taxed) || lines.All(l => !l.Taxed), "Campuran barang kena dan tidak kena pajak belum didukung.");

        // Uang dibulatkan menjauhi nol (fFormatCur); DPP dan pajak memakai Math.Round (bulatPPN).
        static decimal Money(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);
        var subTotal = lines.Sum(l => l.Gross);
        Require(draft.Diskon <= subTotal, "Total Nett tidak boleh minus.");
        var afterDiscount = subTotal - draft.Diskon;
        var anyTaxed = lines[0].Taxed;
        var dpp = draft.KodePajak is null ? 0 : anyTaxed ? Math.Round(afterDiscount * factor) : Math.Round(afterDiscount);
        var taxTotal = anyTaxed ? Math.Round(afterDiscount * percent * factor / 100) : 0;
        var total = afterDiscount + taxTotal;

        var totals = new PurchaseTotals(subTotal, draft.Diskon, dpp, taxTotal, total, lines.Select(l => l.Gross).ToList());
        if (!save) return totals;

        var date = draft.TglForm.Date;
        parameters["tgl"] = date;
        parameters["perTgl"] = date.AddDays(-1);
        parameters["mulai"] = company["dtStartingPeriod"];
        parameters["gudang"] = company["KodeGudang"];
        parameters["mataUang"] = company["KodeMU"];

        var header = new Dictionary<string, object?>(parameters)
        {
            ["nota"] = draft.NotaPemasok, ["sb"] = draft.KodeSyaratBayar, ["pemasok"] = draft.KodePemasok,
            ["gudangFaktur"] = draft.KodeGudang, ["pajak"] = draft.KodePajak, ["persen"] = percentText,
            ["sub"] = subTotal, ["diskon"] = draft.Diskon, ["dpp"] = dpp, ["totalPajak"] = taxTotal, ["total"] = total,
            ["catatan"] = draft.Catatan,
        };

        await Run("INSERT INTO tbfakturbeli (NoForm, TglForm, TglPemasok, TipeForm, bHutangAwal, bCetak, TipeFormUseOverpay, NoFormUseOverpay) VALUES (@noForm, @tgl, @tgl, 'FB', '0', '0', '', '')", header);
        await Run("""
            UPDATE tbfakturbeli SET NoPrefix='', NotaPemasok=@nota, NoFakturPajak='', KodeSB=@sb, KodePemasok=@pemasok,
              KodeGudang=@gudangFaktur, KodeJasaKirim=NULL, TipeKirim='I', StatusKirim='P', KodeMU=@mataUang, KursMU=1, KursInfo='',
              SubTotal=@sub, Diskon2='', TotalDiskon2=@diskon, KodePajak=@pajak, PersenPajak=@persen, bInclusive='0',
              DPP=@dpp, TotalPajak=@totalPajak, BiayaKirim=0, TotalNET=@total, TotalJenis='', TotalQty='', Catatan=@catatan,
              TipePilih='', MemprosesPB='', MemprosesTB='', MemprosesKN='', bLunas='0',
              KodeAkunVia1=NULL, KodeAkunVia2=NULL, KodeAkunSaldo=NULL, JumlahVia1=0, JumlahVia2=0, JumlahSaldo=0,
              JumlahOverpay=0, TotalFBK=0, bPostingHutangEkspedisi='0'
            WHERE NoForm=@noForm
            """, header);
        await Run("""
            UPDATE tbfakturbeli tbt, tbsyaratbayar tbsb
            SET tbt.Termin=tbsb.HariJT, tbt.JatuhTempo=DATE_ADD(tbt.TglPemasok, INTERVAL tbsb.HariJT DAY),
                tbt.TglDiskonSB=DATE_ADD(tbt.TglPemasok, INTERVAL tbsb.HariDiskon DAY), tbt.DiskonSB=tbt.TotalNET-fDiskon(tbt.TotalNET,tbsb.Diskon)
            WHERE tbt.KodeSB=tbsb.Kode AND tbt.KodeSB IS NOT NULL AND tbt.NoForm=@noForm
            """);
        await Run("UPDATE tbfakturbeli tbt SET tbt.Termin=0, tbt.JatuhTempo=tbt.TglPemasok, tbt.TglDiskonSB=tbt.TglPemasok, tbt.DiskonSB=0 WHERE tbt.KodeSB IS NULL AND tbt.NoForm=@noForm");

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            // Bagi dulu baru kali, seperti TokoPro; urutannya menentukan pembulatan nilai pas ,5.
            var cost = subTotal == 0 ? line.Gross : line.Gross - line.Gross * (draft.Diskon / subTotal);
            var net = Money(line.Taxed ? cost * (100 + percent * factor) / 100 : cost);
            var movesStock = line.Item.Type == "BRG";
            await Run("""
                INSERT INTO tbfakturbeli_item (NoForm, NoItem, KodeGudang, KodeBarang, KodeInput, NamaBarang, Qty, Satuan, HargaSatuan,
                  Diskon, DiskonRp, bPajak, JumlahHarga, DiskonRp2, JumlahHargaNET, HargaBeliNET, NETDiskonItem, NETDiskonFaktur,
                  TglExpired, PersenFBK, JumlahFBK, bClosed, QtyK, HargaSatuanK, QtyTerimaK, PB_Terproses, PB_NoItem,
                  TB_Terproses, TB_NoItem, KN_Terproses, KN_NoItem, CatatanItem, QtyR, QtyT, HPPK, FBKK, AvgHargaBeliK, KodeAset, Kubikasi)
                VALUES (@noForm, @no, @gudang, @barang, @barang, @nama, @qty, @satuan, @harga, '', @diskonRp, @kena, @jumlah, 0, @net, @hbn, 0, 0,
                  '9999-12-31', 0, 0, '1', @qtyK, @hargaK, @qtyK, NULL, 0, NULL, 0, NULL, 0, '', @gerak, @gerak, 0, 0, 0, NULL, 0)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["gudang"] = draft.KodeGudang, ["barang"] = line.Draft.KodeBarang,
                    ["nama"] = line.Item.Name, ["qty"] = line.Draft.Qty, ["satuan"] = line.Draft.Satuan, ["harga"] = line.Draft.HargaSatuan,
                    ["diskonRp"] = line.Draft.DiskonRp, ["kena"] = line.Taxed ? "1" : "0", ["jumlah"] = line.Gross, ["net"] = net,
                    ["hbn"] = Money(cost), ["qtyK"] = line.QtyK, ["hargaK"] = Money(net / line.QtyK), ["gerak"] = movesStock ? line.QtyK : 0,
                });
        }

        await Run("""
            UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbfakturbeli_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
            SET tbqty.Qty=tbqty.Qty+t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+t1.QtyR
            WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
            """);
        await Run("UPDATE tbbarang SET bBaruBeli='1' WHERE Kode IN (SELECT KodeBarang FROM tbfakturbeli_item WHERE NoForm=@noForm)");
        await Run("UPDATE tbfakturbeli SET bLunas=IF(TotalNET-JumlahVia1-JumlahVia2-FB_JUMLUNAS(NoForm,'')<=0,'1','0') WHERE NoForm=@noForm AND TipeForm='FB'");
        await Run("""
            UPDATE tbfakturbeli SET
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(tbitem.Qty)+'',' ',tbitem.Satuan) AS QtySat FROM tbfakturbeli_item AS tbitem WHERE tbitem.NoForm=@noForm GROUP BY tbitem.Satuan) AS tb1),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(tbitem.KodeBarang)),0) FROM tbfakturbeli_item AS tbitem WHERE tbitem.NoForm=@noForm)
            WHERE NoForm=@noForm
            """);
        await Run("""
            UPDATE tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem
            SET tbitem.NETDiskonItem=(tbitem.DiskonRp*tbitem.Qty)+tbitem.DiskonRp2,
                tbitem.NETDiskonFaktur=IF(tbt.SubTotal=0,0,(tbitem.JumlahHarga-tbitem.DiskonRp2)*tbt.TotalDiskon2/tbt.SubTotal)
            WHERE tbt.NoForm=@noForm AND tbt.NoForm=tbitem.NoForm
            """);
        foreach (var sql in PurchaseHppSql.UpdateHpp().Concat(PurchaseHppSql.UpdatePurchasePrice()))
        {
            await Run(sql);
        }

        // Faktur kredit tidak dijurnal saat simpan; TokoPro membuatnya saat posting.
        await Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl");
        await Run("DELETE FROM tbju WHERE NoForm=CONCAT('FB/',@noForm)");
        await Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('FB', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=Versi+1");

        var summary = await Row("SELECT TotalQty, TotalJenis FROM tbfakturbeli WHERE NoForm=@noForm") ?? [];
        var log = $"{Text(supplier["Nama"])}|{total.ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"))}|{Text(summary["TotalQty"])} ({Text(summary["TotalJenis"])} jenis)";
        await Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Faktur Pembelian', CONCAT(@noForm,' [',DATE_FORMAT(@tgl,'%Y-%m-%d'),']'), 'BARU', CURDATE(), CURTIME(), @log, '')
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = draft.NoForm, ["tgl"] = date, ["log"] = log });

        await transaction.CommitAsync(cancellationToken);
        return totals;
    }
}
