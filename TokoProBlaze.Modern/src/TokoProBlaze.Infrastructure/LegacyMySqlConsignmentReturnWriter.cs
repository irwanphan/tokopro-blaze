using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record ConsignmentReturnItem(string Konsinyasi, int KonsinyasiItem, string KodeBarang, string Satuan, decimal Qty, string Catatan = "");

/// <param name="DariPemasok">Mengembalikan barang titipan ke pemasok; kalau tidak, barang kita kembali dari pelanggan.</param>
public sealed record ConsignmentReturnDraft(
    string NoForm, DateTime TglForm, bool DariPemasok, string KodePihak, string KodeGudang, string Catatan, List<ConsignmentReturnItem> Items);

public sealed record StoredConsignmentReturn(ConsignmentReturnDraft Draft, int Versi);

public sealed record ConsignmentReturnRow(string NoForm, DateTime TglForm, string Jenis, string Pihak, string Gudang, string Konsinyasi, string Qty, string Catatan);

/// <summary>
/// Retur konsinyasi, meniru frmReturKonsinyasi.vb. Dari pelanggan menambah stok siap jual; ke pemasok mengurangi stok.
/// Barang paket dan nomor seri belum didukung.
/// </summary>
public sealed class LegacyMySqlConsignmentReturnWriter(string connectionString)
{
    private const string ChangedByOther = "Retur konsinyasi sudah diubah atau dihapus user lain. Buka ulang.";

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "RN/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbreturkonsinyasi WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<ConsignmentOutstanding>> OutstandingAsync(bool supplier, string party, string except, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return await ConsignmentFlow.OutstandingAsync(work, supplier, party, except);
    }

    public async Task<List<ConsignmentReturnRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT h.NoForm, h.TglForm, IF(h.TipeKonsinyasi='S','Ke Pemasok','Dari Pelanggan') Jenis,
              IFNULL(IF(h.TipeKonsinyasi='S', s.Nama, c.Nama),'') Pihak, IFNULL(h.KodeGudang,'') Gudang, IFNULL(h.MemprosesKN,'') MemprosesKN,
              IFNULL(h.TotalQty,'') Qty, IFNULL(h.Catatan,'') Catatan
            FROM tbreturkonsinyasi h LEFT JOIN tbpelanggan c ON c.Kode=h.KodePelanggan LEFT JOIN tbpemasok s ON s.Kode=h.KodePemasok
            WHERE h.TglForm BETWEEN @from AND @to ORDER BY h.TglForm DESC, h.NoForm DESC LIMIT 5000
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        return rows.Select(r => new ConsignmentReturnRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Jenis"]), Text(r["Pihak"]),
            Text(r["Gudang"]), Text(r["MemprosesKN"]).TrimEnd(';'), Text(r["Qty"]), Text(r["Catatan"]))).ToList();
    }

    public async Task<StoredConsignmentReturn> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work);
        var items = await work.Rows(
            "SELECT KN_Terproses, KN_NoItem, KodeBarang, Satuan, Qty, IFNULL(CatatanItem,'') CatatanItem FROM tbreturkonsinyasi_item WHERE NoForm=@noForm ORDER BY NoItem");
        var supplier = Text(header["TipeKonsinyasi"]) == "S";
        return new StoredConsignmentReturn(new ConsignmentReturnDraft(
            noForm, Date(header["TglForm"]), supplier, Text(header[supplier ? "KodePemasok" : "KodePelanggan"]), Text(header["KodeGudang"]), Text(header["Catatan"]),
            items.Select(i => new ConsignmentReturnItem(Text(i["KN_Terproses"]), (int)Number(i["KN_NoItem"]), Text(i["KodeBarang"]), Text(i["Satuan"]),
                Number(i["Qty"]), Text(i["CatatanItem"]))).ToList()), versi);
    }

    public async Task SaveAsync(ConsignmentReturnDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        await WriteAsync(draft, userId, workstation, null, cancellationToken);

    public async Task UpdateAsync(ConsignmentReturnDraft draft, int versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        await WriteAsync(draft, userId, workstation, versi, cancellationToken);

    public async Task DeleteAsync(string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work);
        Require(stored == versi, ChangedByOther);
        var date = Date(header["TglForm"]);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, await ReadCompanyAsync(work), date);

        var log = await SummaryAsync(work, header);
        var lines = await ConsignmentFlow.ReadLinesAsync(work, "tbreturkonsinyasi_item");
        var touched = await ReadStockKeysAsync(work);
        await MoveStockAsync(work, back: true);
        await RequireNotNegativeAsync(work, touched);
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('RN/',@noForm)");
        await work.Run("DELETE FROM tbreturkonsinyasi_item WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbreturkonsinyasi WHERE NoForm=@noForm");
        await ConsignmentFlow.RefreshAsync(work, lines, returned: true);
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        // Versi negatif menandai transaksi yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('RN', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private async Task WriteAsync(ConsignmentReturnDraft draft, string userId, string workstation, int? versi, CancellationToken cancellationToken)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            await RunAsync(work, draft, userId, workstation, versi);
            await work.CommitAsync();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    private static async Task RunAsync(Work work, ConsignmentReturnDraft draft, string userId, string workstation, int? versi)
    {
        var edit = versi is not null;
        var date = draft.TglForm.Date;
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Isi qty barang yang diretur.");
        Require(draft.Items.Select(i => (i.Konsinyasi, i.KonsinyasiItem)).Distinct().Count() == draft.Items.Count, "Baris konsinyasi yang sama terisi dua kali.");

        var company = await ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);
        var perItem = await LegacyMySqlItemWarehouse.ReadAsync(work);
        Require(await work.Row("SELECT Kode FROM tbgudang WHERE Kode=@kode", new() { ["kode"] = draft.KodeGudang }) is not null, "Gudang belum diisi.");
        Require(await work.Row(draft.DariPemasok ? "SELECT Kode FROM tbpemasok WHERE Kode=@kode" : "SELECT Kode FROM tbpelanggan WHERE Kode=@kode",
            new() { ["kode"] = draft.KodePihak }) is not null, draft.DariPemasok ? "Pemasok belum dipilih." : "Pelanggan belum dipilih.");

        var beforeLog = "";
        var touched = new HashSet<(string Code, string Warehouse)>();
        var affected = new HashSet<(string NoForm, int NoItem)>();
        if (edit)
        {
            var (header, current) = await ReadEditableAsync(work);
            Require(current == versi, ChangedByOther);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
            beforeLog = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{await SummaryAsync(work, header)}";
            affected = await ConsignmentFlow.ReadLinesAsync(work, "tbreturkonsinyasi_item");
            touched = await ReadStockKeysAsync(work);
            await MoveStockAsync(work, back: true);
            await work.Run("DELETE FROM tbreturkonsinyasi_item WHERE NoForm=@noForm");
            await ConsignmentFlow.RefreshAsync(work, affected, returned: true);
        }
        else
        {
            Require(await work.Row("SELECT NoForm FROM tbreturkonsinyasi WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run("INSERT INTO tbreturkonsinyasi (NoForm, TglForm, bCetak) VALUES (@noForm, @tgl, '0')", new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }

        var leaving = new Dictionary<(string Code, string Warehouse), (string Name, decimal Qty)>();
        var sources = new List<string>();
        for (var i = 0; i < draft.Items.Count; i++)
        {
            var item = draft.Items[i];
            Require(item.Qty > 0, "Qty belum diisi.");
            var source = await ConsignmentFlow.RequireAsync(work, draft.DariPemasok, draft.KodePihak, date, item.Konsinyasi, item.KonsinyasiItem,
                item.KodeBarang, item.Satuan, item.Qty, "");
            var code = Text(source["KodeBarang"]);
            var name = Text(source["NamaBarang"]);
            var qtyK = Number(source["Ambil"]);
            var goods = await work.Row("SELECT KodeTipeBarang FROM tbbarang WHERE Kode=@kode", new() { ["kode"] = code });
            var stock = goods is not null && Text(goods["KodeTipeBarang"]) == "BRG";
            var warehouse = perItem ? Text(source["KodeGudang"]) : draft.KodeGudang;
            var ready = !stock ? 0 : draft.DariPemasok ? -qtyK : qtyK;
            if (stock)
            {
                touched.Add((code, warehouse));
                if (draft.DariPemasok) leaving[(code, warehouse)] = (name, leaving.GetValueOrDefault((code, warehouse)).Qty + qtyK);
                Require(await work.Row("SELECT KodeBarang FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang LIMIT 1",
                    new() { ["barang"] = code, ["gudang"] = warehouse }) is not null, $"'{name}' belum terdaftar di {warehouse}.");
            }

            affected.Add((item.Konsinyasi, item.KonsinyasiItem));
            sources.Add(item.Konsinyasi);
            await work.Run("""
                INSERT INTO tbreturkonsinyasi_item (NoForm, NoItem, KodeGudang, KodeBarang, KodeInput, NamaBarang, Qty, Satuan, QtyK,
                  KN_Terproses, KN_NoItem, CatatanItem, KodePaket, QtyR, QtyT)
                VALUES (@noForm, @no, @gudang, @barang, @barang, @nama, @qty, @satuan, @qtyK, @konsinyasi, @baris, @catatan, NULL, @qtyR, @qtyT)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["gudang"] = warehouse, ["barang"] = code, ["nama"] = name, ["qty"] = item.Qty,
                    ["satuan"] = Text(source["Satuan"]), ["qtyK"] = qtyK, ["konsinyasi"] = item.Konsinyasi, ["baris"] = item.KonsinyasiItem,
                    ["catatan"] = item.Catatan, ["qtyR"] = ready, ["qtyT"] = draft.DariPemasok ? ready : 0,
                });
        }

        // Barang yang dikembalikan ke pemasok harus masih ada.
        foreach (var ((code, warehouse), (name, qty)) in leaving)
        {
            var stock = await work.Row("SELECT IFNULL(SUM(QtyReady),0) QtyReady FROM tbqty WHERE KodeBarang=@barang AND KodeGudang=@gudang",
                new() { ["barang"] = code, ["gudang"] = warehouse });
            var available = Number(stock!["QtyReady"]);
            Require(qty <= available, $"Stok '{name}' di {warehouse} tidak cukup (tersedia {available:0.##}).");
        }

        await MoveStockAsync(work, back: false);
        await RequireNotNegativeAsync(work, touched);
        await ConsignmentFlow.RefreshAsync(work, affected, returned: true);

        await work.Run("""
            UPDATE tbreturkonsinyasi SET TglForm=@tgl, NoPrefix='', TipeKonsinyasi=@tipe, KodePelanggan=@pelanggan, KodePemasok=@pemasok,
              KodeGudang=@gudang, Catatan=@catatan, MemprosesKN=@sumber,
              TotalQty=(SELECT GROUP_CONCAT(QtySat SEPARATOR ', ') FROM
                         (SELECT CONCAT(SUM(i.Qty)+'',' ',i.Satuan) AS QtySat FROM tbreturkonsinyasi_item i WHERE i.NoForm=@noForm GROUP BY i.Satuan) AS t),
              TotalJenis=(SELECT IFNULL(COUNT(DISTINCT(i.KodeBarang)),0) FROM tbreturkonsinyasi_item i WHERE i.NoForm=@noForm)
            WHERE NoForm=@noForm
            """,
            new()
            {
                ["noForm"] = draft.NoForm, ["tgl"] = date, ["tipe"] = draft.DariPemasok ? "S" : "C",
                ["pelanggan"] = draft.DariPemasok ? null : draft.KodePihak, ["pemasok"] = draft.DariPemasok ? draft.KodePihak : null,
                ["gudang"] = draft.KodeGudang, ["catatan"] = draft.Catatan, ["sumber"] = string.Join(" ", sources.Distinct().Select(s => s + ";")),
            });
        await work.Run("UPDATE tbumum SET TglReposting=@tgl WHERE TglReposting>@tgl", new() { ["tgl"] = date });
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('RN/',@noForm)");
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('RN', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = await SummaryAsync(work, (await work.Row("SELECT * FROM tbreturkonsinyasi WHERE NoForm=@noForm"))!);
        if (edit) await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
        else await LogAsync(work, userId, workstation, "BARU", date, summary, "");
    }

    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work)
    {
        var header = await work.Row("SELECT * FROM tbreturkonsinyasi WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Retur konsinyasi tidak ditemukan.");
        Require(Text(header["NoPrefix"]) == "" && !Flag(header["bClosed"])
            && await work.Row("SELECT NoItem FROM tbreturkonsinyasi_item WHERE NoForm=@noForm AND (KodePaket IS NOT NULL OR IFNULL(KN_Terproses,'')='') LIMIT 1") is null
            && await work.Row("SELECT NoForm FROM tbsn WHERE TipeForm='RN' AND NoForm=@noForm LIMIT 1") is null,
            "Retur ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row("SELECT Versi FROM tbversiform WHERE TipeForm='RN' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    /// <summary>Terapkan (atau batalkan, kalau back) perubahan stok menurut baris yang tersimpan.</summary>
    private static Task MoveStockAsync(Work work, bool back) => work.Run("""
        UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM tbreturkonsinyasi_item WHERE NoForm=@noForm GROUP BY KodeGudang, KodeBarang) t1
        SET tbqty.Qty=tbqty.Qty+@arah*t1.QtyT, tbqty.QtyReady=tbqty.QtyReady+@arah*t1.QtyR
        WHERE tbqty.KodeGudang=t1.KodeGudang AND tbqty.KodeBarang=t1.KodeBarang
        """, new() { ["noForm"] = work.Parameters["noForm"], ["arah"] = back ? -1 : 1 });

    private static async Task<HashSet<(string Code, string Warehouse)>> ReadStockKeysAsync(Work work) =>
        (await work.Rows("SELECT KodeBarang, KodeGudang FROM tbreturkonsinyasi_item WHERE NoForm=@noForm AND (QtyR<>0 OR QtyT<>0)"))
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

    /// <summary>"Pelanggan|nama|qty (n jenis)" seperti yang dicatat TokoPro.</summary>
    private static async Task<string> SummaryAsync(Work work, Dictionary<string, object> header)
    {
        var supplier = Text(header["TipeKonsinyasi"]) == "S";
        var party = await work.Row(supplier ? "SELECT Nama FROM tbpemasok WHERE Kode=@kode" : "SELECT Nama FROM tbpelanggan WHERE Kode=@kode",
            new() { ["kode"] = Text(header[supplier ? "KodePemasok" : "KodePelanggan"]) });
        return $"{(supplier ? "Pemasok" : "Pelanggan")}|{(party is null ? "" : Text(party["Nama"]))}|{Text(header["TotalQty"])} ({Text(header["TotalJenis"])} jenis)";
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Retur Konsinyasi', CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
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
