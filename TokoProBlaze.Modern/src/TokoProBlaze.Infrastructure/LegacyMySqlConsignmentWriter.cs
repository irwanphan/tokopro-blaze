using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="Diskon">Persen, misalnya "11,76" atau "20+5". Kalau diisi, DiskonRp dihitung darinya.</param>
public sealed record ConsignmentDraftItem(
    string KodeBarang, decimal Qty, string Satuan, decimal HargaSatuan, string Diskon = "", decimal DiskonRp = 0, bool? Pajak = null,
    string Catatan = "", DateTime? TglExpired = null, string? KodeGudang = null);

/// <param name="DariPemasok">Titipan dari pemasok; kalau tidak, barang kita yang dititipkan ke pelanggan.</param>
public sealed record ConsignmentDraft(
    string NoForm, DateTime TglForm, bool DariPemasok, string KodePihak, string KodeGudang, string? KodePajak, decimal Diskon, string Catatan,
    List<ConsignmentDraftItem> Items);

public sealed record StoredConsignment(ConsignmentDraft Draft, int Versi);

public sealed record ConsignmentTotals(List<decimal> Jumlah, decimal SubTotal, decimal Diskon, decimal Dpp, decimal Pajak, decimal Total);

public sealed record ConsignmentRow(
    string NoForm, DateTime TglForm, string Jenis, string Pihak, string Gudang, string Qty, decimal Total, string Catatan);

/// <summary>
/// Konsinyasi, meniru frmKonsinyasi.vb. Ke pelanggan hanya mengurangi stok siap jual (barangnya masih milik kita);
/// dari pemasok menambah stok dan ikut menghitung HPP. Jurnalnya dibuat TokoPro saat reposting.
/// Harga termasuk pajak, diskon persen di kaki, mata uang asing, barang paket, dan nomor seri belum didukung.
/// </summary>
public sealed class LegacyMySqlConsignmentWriter(string connectionString)
{
    private const string ChangedByOther = "Konsinyasi sudah diubah atau dihapus user lain. Buka ulang.";
    private const string Table = "tbkonsinyasi";

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "KN/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbkonsinyasi WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<ConsignmentRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT h.NoForm, h.TglForm, IF(h.TipeKonsinyasi='S','Dari Pemasok','Ke Pelanggan') Jenis,
              IFNULL(IF(h.TipeKonsinyasi='S', s.Nama, c.Nama),'') Pihak, IFNULL(h.KodeGudang,'') Gudang, IFNULL(h.TotalQty,'') Qty,
              IFNULL(h.TotalNET,0) Total, IFNULL(h.Catatan,'') Catatan
            FROM tbkonsinyasi h LEFT JOIN tbpelanggan c ON c.Kode=h.KodePelanggan LEFT JOIN tbpemasok s ON s.Kode=h.KodePemasok
            WHERE h.TglForm BETWEEN @from AND @to ORDER BY h.TglForm DESC, h.NoForm DESC LIMIT 5000
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        return rows.Select(r => new ConsignmentRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Jenis"]), Text(r["Pihak"]),
            Text(r["Gudang"]), Text(r["Qty"]), Number(r["Total"]), Text(r["Catatan"]))).ToList();
    }

    public async Task<StoredConsignment> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows(
            "SELECT KodeBarang, KodeGudang, Qty, Satuan, HargaSatuan, IFNULL(Diskon,'') Diskon, DiskonRp, bPajak, IFNULL(CatatanItem,'') CatatanItem, TglExpired FROM tbkonsinyasi_item WHERE NoForm=@noForm ORDER BY NoItem");
        var supplier = Text(header["TipeKonsinyasi"]) == "S";
        return new StoredConsignment(new ConsignmentDraft(
            noForm, Date(header["TglForm"]), supplier, Text(header[supplier ? "KodePemasok" : "KodePelanggan"]), Text(header["KodeGudang"]),
            Text(header["KodePajak"]) is { Length: > 0 } pajak ? pajak : null, Number(header["TotalDiskon2"]), Text(header["Catatan"]),
            items.Select(i => new ConsignmentDraftItem(Text(i["KodeBarang"]), Number(i["Qty"]), Text(i["Satuan"]), Number(i["HargaSatuan"]),
                Text(i["Diskon"]), Number(i["DiskonRp"]), Flag(i["bPajak"]), Text(i["CatatanItem"]), LegacyMySqlExpiry.FromDb(i["TglExpired"]),
                Text(i["KodeGudang"]))).ToList()), versi);
    }

    /// <summary>Total seperti yang akan disimpan, tanpa menyimpan apa pun.</summary>
    public async Task<ConsignmentTotals> PreviewAsync(ConsignmentDraft draft, int? versi, CancellationToken cancellationToken = default)
    {
        // Tidak di-commit: transaksinya dibatalkan saat work dibuang.
        await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
        return await RunAsync(work, draft, "", "", versi, save: false);
    }

    public Task<ConsignmentTotals> SaveAsync(ConsignmentDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task<ConsignmentTotals> UpdateAsync(ConsignmentDraft draft, int versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        var date = Date(header["TglForm"]);
        var company = await ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
        SetCostParameters(work, company, date, Text(header["KodeGudang"]));

        var log = await SummaryAsync(work, header);
        var touched = await ReadStockKeysAsync(work);
        if (Text(header["TipeKonsinyasi"]) == "S")
        {
            foreach (var sql in PurchaseHppSql.UpdatePurchasePrice(excludeThisInvoice: true, table: Table)) await work.Run(sql);
        }

        await MoveStockAsync(work, back: true);
        await RequireNotNegativeAsync(work, touched);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('KN/',@noForm)");
        await work.Run("DELETE FROM tbkonsinyasi_item WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbkonsinyasi WHERE NoForm=@noForm");
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        // Versi negatif menandai transaksi yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('KN', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private async Task<ConsignmentTotals> WriteAsync(ConsignmentDraft draft, string userId, string workstation, int? versi, CancellationToken cancellationToken)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            var totals = await RunAsync(work, draft, userId, workstation, versi, save: true);
            await work.CommitAsync();
            return totals;
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    private sealed record Line(
        ConsignmentDraftItem Draft, string Code, string Name, string Unit, string Warehouse, bool Stock, bool Taxed, decimal QtyK, decimal DiskonRp, decimal Gross);

    private static async Task<ConsignmentTotals> RunAsync(Work work, ConsignmentDraft draft, string userId, string workstation, int? versi, bool save)
    {
        var edit = versi is not null;
        var date = draft.TglForm.Date;
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Barang belum diisi.");
        Require(draft.Diskon >= 0, "Diskon tidak boleh minus.");

        var company = await ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
        var perItem = await LegacyMySqlItemWarehouse.ReadAsync(work);
        string Warehouse(ConsignmentDraftItem item) => perItem && !string.IsNullOrEmpty(item.KodeGudang) ? item.KodeGudang : draft.KodeGudang;
        foreach (var code in draft.Items.Select(Warehouse).Append(draft.KodeGudang).Distinct())
        {
            Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = code }) is not null, "Gudang belum diisi.");
        }

        var party = await work.Row(draft.DariPemasok ? "SELECT * FROM tbpemasok WHERE Kode=@kode" : "SELECT * FROM tbpelanggan WHERE Kode=@kode",
            new() { ["kode"] = draft.KodePihak });
        Require(!save || party is not null, draft.DariPemasok ? "Pemasok belum dipilih." : "Pelanggan belum dipilih.");

        var percentText = "";
        decimal percent = 0, factor = 1;
        if (!string.IsNullOrEmpty(draft.KodePajak))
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
                "SELECT Kode, Nama, KodeTipeBarang, bSerialNumber, bPajakJual, bPajakBeli, Satuan1, Satuan2, Satuan3, Satuan4, QtyBagi1, QtyBagi2, QtyBagi3 FROM tbbarang WHERE Kode=@kode",
                new() { ["kode"] = item.KodeBarang })
                ?? throw new PurchaseRejectedException($"Barang '{item.KodeBarang}' tidak ditemukan.");
            var name = Text(row["Nama"]);
            var type = Text(row["KodeTipeBarang"]);
            Require(type is "BRG" or "NON" or "JAS", $"'{name}' belum didukung di konsinyasi.");
            Require(!Flag(row["bSerialNumber"]), $"'{name}' memakai nomor seri; belum didukung.");
            Require(item.Qty > 0, "Qty belum diisi.");
            Require(item.HargaSatuan >= 0 && item.DiskonRp >= 0, "Harga atau diskon salah.");
            var units = new[] { Text(row["Satuan1"]), Text(row["Satuan2"]), Text(row["Satuan3"]), Text(row["Satuan4"]) };
            var unit = Array.FindIndex(units, u => u != "" && u.Equals(item.Satuan, StringComparison.OrdinalIgnoreCase));
            Require(unit >= 0, $"Satuan salah untuk '{name}'.");
            decimal[] factors = [Number(row["QtyBagi1"]), Number(row["QtyBagi2"]), Number(row["QtyBagi3"]), 1];
            var qtyK = item.Qty * (factors[unit] == 0 ? 1 : factors[unit]);
            var percentOff = item.Diskon.Trim().Replace('.', ',');
            var discount = percentOff != "" ? LegacyMySqlSalesWriter.DiscountAmount(item.HargaSatuan, percentOff) : item.DiskonRp;
            Require(discount <= item.HargaSatuan, "Diskon melebihi harga.");
            var taxed = !string.IsNullOrEmpty(draft.KodePajak) && (item.Pajak ?? Flag(row[draft.DariPemasok ? "bPajakBeli" : "bPajakJual"]));
            lines.Add(new Line(item, Text(row["Kode"]), name, units[unit], Warehouse(item), type == "BRG", taxed, qtyK, discount,
                item.Qty * (item.HargaSatuan - discount)));
        }

        var subTotal = lines.Sum(l => l.Gross);
        Require(draft.Diskon <= subTotal, "Total Nett tidak boleh minus.");
        decimal AfterDiscount(decimal amount) => subTotal == 0 ? amount : amount - amount * (draft.Diskon / subTotal);
        var taxable = AfterDiscount(lines.Where(l => l.Taxed).Sum(l => l.Gross));
        var exact = Text(company["SettingLain"]).Contains("|bDPPPPNDesimal|");
        decimal Rounded(decimal value) => exact ? value : Math.Round(value);
        var dpp = taxable > 0 ? Rounded(taxable * factor) : 0;
        var taxTotal = taxable > 0 ? Rounded(taxable * percent * factor / 100) : 0;
        var total = subTotal - draft.Diskon + taxTotal;
        var totals = new ConsignmentTotals(lines.Select(l => l.Gross).ToList(), subTotal, draft.Diskon, dpp, taxTotal, total);
        if (!save) return totals;

        SetCostParameters(work, company, date, draft.KodeGudang);
        var beforeLog = "";
        var touched = new HashSet<(string Code, string Warehouse)>();
        var oldAddress = "";
        if (edit)
        {
            var (header, current) = await ReadEditableAsync(work);
            Require(current == versi, ChangedByOther);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
            beforeLog = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{await SummaryAsync(work, header)}";
            if (Text(header[draft.DariPemasok ? "KodePemasok" : "KodePelanggan"]) == draft.KodePihak) oldAddress = Text(header["AlamatTujuan"]);
            touched = await ReadStockKeysAsync(work);
            // Harga beli master dikembalikan ke transaksi lain sebelum baris lama dibuang.
            if (Text(header["TipeKonsinyasi"]) == "S")
            {
                foreach (var sql in PurchaseHppSql.UpdatePurchasePrice(excludeThisInvoice: true, table: Table)) await work.Run(sql);
            }

            await MoveStockAsync(work, back: true);
            await work.Run("DELETE FROM tbkonsinyasi_item WHERE NoForm=@noForm");
        }

        if (!edit)
        {
            Require(await work.Row("SELECT NoForm FROM tbkonsinyasi WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("INSERT INTO tbkonsinyasi (NoForm, TglForm, Status, bCetak) VALUES (@noForm, @tgl, 'A', '0')",
                new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }

        var leaving = new Dictionary<(string Code, string Warehouse), (string Name, decimal Qty)>();
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var item = line.Draft;
            var after = AfterDiscount(line.Gross);
            var net = Math.Round(line.Taxed ? after * (100 + percent * factor) / 100 : after, 0, MidpointRounding.AwayFromZero);
            var ready = !line.Stock ? 0 : draft.DariPemasok ? line.QtyK : -line.QtyK;
            if (line.Stock)
            {
                touched.Add((line.Code, line.Warehouse));
                if (!draft.DariPemasok) leaving[(line.Code, line.Warehouse)] = (line.Name, leaving.GetValueOrDefault((line.Code, line.Warehouse)).Qty + line.QtyK);
                Require(await work.Row("SELECT KodeBarang FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1",
                    new() { ["barang"] = line.Code, ["gudang"] = line.Warehouse }) is not null, $"'{line.Name}' belum terdaftar di {line.Warehouse}.");
            }

            await work.Run("""
                INSERT INTO tbkonsinyasi_item (NoForm, NoItem, KodeGudang, KodeBarang, KodeInput, NamaBarang, Qty, Satuan, HargaSatuan, Diskon, DiskonRp, bPajak,
                  JumlahHarga, DiskonRp2, JumlahHargaNET, HargaBeliNET, NETDiskonItem, NETDiskonFaktur, bClosed, bClosedByUser, QtyK, HargaSatuanK,
                  QtyTerjualK, QtyReturK, CatatanItem, KodePaket, QtyR, QtyT, HPPK, FBKK, AvgHargaBeliK, TglExpired)
                VALUES (@noForm, @no, @gudang, @barang, @barang, @nama, @qty, @satuan, @harga, @diskon, @diskonRp, @pajak,
                  @jumlah, 0, @net, @beli, @diskonItem, @diskonFaktur, '0', '0', @qtyK, @hargaK, 0, 0, @catatan, NULL, @qtyR, @qtyT, 0, 0, 0, @expired)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["gudang"] = line.Warehouse, ["barang"] = line.Code, ["nama"] = line.Name,
                    ["qty"] = item.Qty, ["satuan"] = line.Unit, ["harga"] = item.HargaSatuan, ["diskon"] = item.Diskon.Trim().Replace('.', ','),
                    ["diskonRp"] = line.DiskonRp, ["pajak"] = line.Taxed ? "1" : "0", ["jumlah"] = line.Gross, ["net"] = net, ["beli"] = after,
                    ["diskonItem"] = line.DiskonRp * item.Qty, ["diskonFaktur"] = subTotal == 0 ? 0 : line.Gross * draft.Diskon / subTotal,
                    ["qtyK"] = line.QtyK, ["hargaK"] = Math.Round(net / line.QtyK, 0, MidpointRounding.AwayFromZero), ["catatan"] = item.Catatan,
                    ["qtyR"] = ready, ["qtyT"] = draft.DariPemasok ? ready : 0, ["expired"] = LegacyMySqlExpiry.ToDb(item.TglExpired),
                });
        }

        // Stok yang dititipkan harus tersedia.
        foreach (var ((code, warehouse), (name, qty)) in leaving)
        {
            var stock = await work.Row("SELECT IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = code, ["gudang"] = warehouse });
            var available = Number(stock!["QtyReady"]);
            Require(qty <= available, $"Stok '{name}' di {warehouse} tidak cukup (tersedia {available:0.##}).");
        }

        await MoveStockAsync(work, back: false);
        await RequireNotNegativeAsync(work, touched);

        var address = oldAddress;
        if (address == "")
        {
            string Field(string column) => party!.TryGetValue(column, out var value) ? Text(value) : "";
            var phone = Field("Telp");
            var mobile = Field("NoHP");
            address = string.Join("\r\n", Field("Alamat"), Field("Kota"), phone + (phone + mobile != "" ? " / " : "") + mobile).Trim('\r', '\n', ' ');
        }

        await work.Run("""
            UPDATE tbkonsinyasi SET TglForm=@tgl, NoPrefix='', TipeKonsinyasi=@tipe, KodePelanggan=@pelanggan, KodePemasok=@pemasok, AlamatTujuan=@alamat,
              KodeGudang=@gudang, KodeMU=@mataUang, KursMU=1, KursInfo='', SubTotal=@sub, Diskon2='', TotalDiskon2=@diskon, KodePajak=@pajak,
              PersenPajak=@persen, bInclusive='0', DPP=@dpp, TotalPajak=@totalPajak, TotalNET=@total, Catatan=@catatan, bClosed='0',
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(i.Qty)+'',' ',i.Satuan) AS QtySat FROM tbkonsinyasi_item i WHERE i.NoForm=@noForm GROUP BY i.Satuan) AS t),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(i.KodeBarang)),0) FROM tbkonsinyasi_item i WHERE i.NoForm=@noForm)
            WHERE NoForm=@noForm
            """,
            new()
            {
                ["noForm"] = draft.NoForm, ["tgl"] = date, ["tipe"] = draft.DariPemasok ? "S" : "C",
                ["pelanggan"] = draft.DariPemasok ? null : draft.KodePihak, ["pemasok"] = draft.DariPemasok ? draft.KodePihak : null,
                ["alamat"] = address, ["gudang"] = draft.KodeGudang, ["mataUang"] = company["KodeMU"], ["sub"] = subTotal, ["diskon"] = draft.Diskon,
                ["pajak"] = string.IsNullOrEmpty(draft.KodePajak) ? null : draft.KodePajak, ["persen"] = percentText, ["dpp"] = dpp,
                ["totalPajak"] = taxTotal, ["total"] = total, ["catatan"] = draft.Catatan,
            });

        if (draft.DariPemasok)
        {
            // HPP rata-rata dihitung dari posisi sehari sebelumnya.
            work.Parameters["perTgl"] = date.AddDays(-1);
            foreach (var sql in PurchaseHppSql.UpdateHpp(Table)) await work.Run(sql);
            work.Parameters["perTgl"] = date;
        }

        foreach (var sql in PurchaseHppSql.UpdatePurchasePrice(table: Table)) await work.Run(sql);

        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('KN/',@noForm)");
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('KN', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = await SummaryAsync(work, (await work.Row("SELECT * FROM tbkonsinyasi WHERE NoForm=@noForm"))!);
        if (edit) await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
        else await LogAsync(work, userId, workstation, "BARU", date, summary, "");
        return totals;
    }

    private static void SetCostParameters(Work work, Dictionary<string, object> company, DateTime date, string warehouse)
    {
        work.Parameters["tgl"] = date;
        work.Parameters["perTgl"] = date;
        work.Parameters["mulai"] = company["dtStartingPeriod"];
        work.Parameters["gudang"] = warehouse;
        work.Parameters["mataUang"] = company["KodeMU"];
    }

    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbkonsinyasi WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Konsinyasi tidak ditemukan.");
        Require(await work.Row("""
            SELECT NoForm FROM tbfakturjual_item WHERE KN_Terproses=@noForm
            UNION ALL SELECT NoForm FROM tbfakturbeli_item WHERE KN_Terproses=@noForm
            UNION ALL SELECT NoForm FROM tbreturkonsinyasi_item WHERE KN_Terproses=@noForm
            UNION ALL SELECT NoForm FROM tbkonsinyasi_item WHERE NoForm=@noForm AND (QtyTerjualK<>0 OR QtyReturK<>0)
            LIMIT 1
            """) is null, "Konsinyasi sudah dipakai faktur atau retur; tidak bisa diubah atau dihapus.");
        Require(Text(header["NoPrefix"]) == "" && Text(header["Diskon2"]) == "" && !Flag(header["bInclusive"]) && !Flag(header["bClosed"])
            && Number(header["KursMU"]) == 1
            && await work.Row("SELECT NoItem FROM tbkonsinyasi_item WHERE NoForm=@noForm AND (KodePaket IS NOT NULL OR DiskonRp2<>0) LIMIT 1") is null
            && await work.Row("SELECT NoForm FROM tbsn WHERE TipeForm='KN' AND NoForm=@noForm LIMIT 1") is null,
            "Konsinyasi ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='KN' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    /// <summary>Terapkan (atau batalkan, kalau back) perubahan stok menurut baris yang tersimpan.</summary>
    private static Task MoveStockAsync(Work work, bool back) => work.Run("""
        UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbkonsinyasi_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
        SET tbqty.Qty=tbqty.Qty+@arah*t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+@arah*t1.QtyR
        WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
        """, new() { ["noForm"] = work.Parameters["noForm"], ["arah"] = back ? -1 : 1 });

    private static async Task<HashSet<(string Code, string Warehouse)>> ReadStockKeysAsync(Work work) =>
        (await work.Rows("SELECT KodeBarang, KodeGudang FROM tbkonsinyasi_item WHERE NoForm=@noForm AND (QtyR<>0 OR QtyT<>0)"))
            .Select(r => (Text(r["KodeBarang"]), Text(r["KodeGudang"]))).ToHashSet();

    private static async Task RequireNotNegativeAsync(Work work, IEnumerable<(string Code, string Warehouse)> keys)
    {
        foreach (var (code, warehouse) in keys)
        {
            var row = await work.Row("SELECT IFNULL(SUM(Qty),0) Qty, IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = code, ["gudang"] = warehouse });
            Require(Number(row!["Qty"]) >= 0 && Number(row["QtyReady"]) >= 0,
                $"Stok {code} di {warehouse} akan minus; barangnya sudah terpakai transaksi lain.");
        }
    }

    private static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work)
    {
        var company = await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        var settings = Text(company["SettingLain"]);
        Require(!settings.Contains("|bPakaiCabang|") && !settings.Contains("|Proyek|"), "Pemisahan cabang / proyek belum didukung; simpan lewat TokoPro lama.");
        return company;
    }

    /// <summary>"Pelanggan|nama|total|qty (n jenis)" seperti yang dicatat TokoPro.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> header)
    {
        var supplier = Text(header["TipeKonsinyasi"]) == "S";
        var party = await work.Row(supplier ? "SELECT Nama FROM tbpemasok WHERE Kode=@kode" : "SELECT Nama FROM tbpelanggan WHERE Kode=@kode",
            new() { ["kode"] = Text(header[supplier ? "KodePemasok" : "KodePelanggan"]) });
        var total = Number(header["TotalNET"]).ToString("N0", CultureInfo.GetCultureInfo("id-ID"));
        return $"{(supplier ? "Pemasok" : "Pelanggan")}|{(party is null ? "" : Text(party["Nama"]))}|{total}|{Text(header["TotalQty"])} ({Text(header["TotalJenis"])} jenis)";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Konsinyasi', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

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
