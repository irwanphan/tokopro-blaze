using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="Prorata">Jumlah bulan pembebanan; 0 berarti langsung jadi biaya. Hanya untuk kas keluar.</param>
public sealed record CashDraftLine(string KodeAkun, string Keterangan, decimal Jumlah, int Prorata = 0);

/// <param name="Pihak">Dibayar kepada (kas keluar) atau diterima dari (kas masuk).</param>
public sealed record CashDraft(
    string NoForm, DateTime TglForm, string Pihak, string Catatan, List<CashDraftLine> Items,
    string KodeKas1, decimal Jumlah1, string? KodeKas2 = null, decimal Jumlah2 = 0);
public sealed record StoredCash(CashDraft Draft, int Versi);
public sealed record CashRow(string NoForm, DateTime TglForm, string Pihak, string Kas, decimal Total, string Catatan);
public sealed record CashAccount(string Kode, string Nama);
public sealed record CashAccounts(List<CashAccount> Kas, List<CashAccount> Semua);

/// <summary>
/// Pengeluaran Lainnya (KK) dan Penerimaan Lainnya (KM), termasuk jurnalnya yang ditulis TokoPro saat simpan.
/// Giro, mata uang asing, saldo bayar, aset, divisi, proyek, dan biaya untuk faktur pembelian belum didukung.
/// </summary>
public sealed class LegacyMySqlCashWriter(string connectionString)
{
    private const string ChangedByOther = "Transaksi sudah diubah atau dihapus user lain. Buka ulang.";

    private sealed record Kind(string Code, string Table, string Party, string LogType);
    private static Kind KindOf(bool isOut) => isOut
        ? new("KK", "tbkaskeluar", "Kepada", "Pengeluaran Lainnya")
        : new("KM", "tbkasmasuk", "Dari", "Penerimaan Lainnya");

    private sealed record Posting(string Account, string Note, decimal Debit, decimal Credit);

    public async Task<string> NextNumberAsync(bool isOut, DateTime date, CancellationToken cancellationToken = default)
    {
        var kind = KindOf(isOut);
        var prefix = kind.Code + "/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row($"SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM {kind.Table} WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<CashRow>> ListAsync(bool isOut, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var kind = KindOf(isOut);
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows($"""
            SELECT h.NoForm, h.TglForm, IFNULL(h.{kind.Party},'') Pihak,
              CONCAT_WS(', ', a.Nama, b.Nama) Kas, IFNULL(h.TotalNET,0) Total, IFNULL(h.Catatan,'') Catatan
            FROM {kind.Table} h LEFT JOIN tbakun a ON a.Kode=h.KodeAkunVia1 LEFT JOIN tbakun b ON b.Kode=h.KodeAkunVia2
            WHERE h.TglForm BETWEEN @from AND @to ORDER BY h.TglForm DESC, h.NoForm DESC LIMIT 5000
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        return rows.Select(r => new CashRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Pihak"]), Text(r["Kas"]), Number(r["Total"]), Text(r["Catatan"]))).ToList();
    }

    public async Task<CashAccounts> AccountsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT Kode, Nama, IFNULL(bRekeningKas,'0') Kas FROM tbakun WHERE IFNULL(bMaster,'0')='0' ORDER BY Kode
            """);
        static CashAccount Account(Dictionary<string, object> r) => new(Text(r["Kode"]), Text(r["Nama"]));
        return new CashAccounts(rows.Where(r => Flag(r["Kas"])).Select(Account).ToList(), rows.Select(Account).ToList());
    }

    public async Task<StoredCash> LoadAsync(bool isOut, string noForm, CancellationToken cancellationToken = default)
    {
        var kind = KindOf(isOut);
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, versi) = await ReadEditableAsync(work, kind);
        var prorata = isOut ? "IFNULL(Prorata,0)" : "0";
        var items = await work.Rows($"SELECT KodeAkun, IFNULL(Keterangan,'') Keterangan, Jumlah, {prorata} Prorata FROM {kind.Table}_item WHERE NoForm=@noForm ORDER BY NoItem");
        return new StoredCash(new CashDraft(
            noForm, Date(header["TglForm"]), Text(header[kind.Party]), Text(header["Catatan"]),
            items.Select(i => new CashDraftLine(Text(i["KodeAkun"]), Text(i["Keterangan"]), Number(i["Jumlah"]), (int)Number(i["Prorata"]))).ToList(),
            Text(header["KodeAkunVia1"]), Number(header["JumlahVia1"]),
            Text(header["KodeAkunVia2"]) == "" ? null : Text(header["KodeAkunVia2"]), Number(header["JumlahVia2"])), versi);
    }

    public Task SaveAsync(bool isOut, CashDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(KindOf(isOut), draft, userId, workstation, null, cancellationToken);

    public Task UpdateAsync(bool isOut, CashDraft draft, int versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(KindOf(isOut), draft, userId, workstation, versi, cancellationToken);

    public async Task DeleteAsync(bool isOut, string noForm, int versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        var kind = KindOf(isOut);
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var (header, stored) = await ReadEditableAsync(work, kind);
        Require(stored == versi, ChangedByOther);
        var date = Date(header["TglForm"]);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, await ReadCompanyAsync(work), date);

        var log = Summary(kind, header);
        await DeleteJournalAsync(work, kind);
        await work.Run($"DELETE FROM {kind.Table}_item WHERE NoForm=@noForm");
        await work.Run($"DELETE FROM {kind.Table} WHERE NoForm=@noForm");
        // Versi negatif menandai transaksi yang sudah dihapus.
        await work.Run($"INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('{kind.Code}', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, kind, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private async Task WriteAsync(Kind kind, CashDraft draft, string userId, string workstation, int? versi, CancellationToken cancellationToken)
    {
        try
        {
            await using var work = await Work.OpenAsync(connectionString, draft.NoForm, cancellationToken);
            await RunAsync(work, kind, draft, userId, workstation, versi);
            await work.CommitAsync();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"No Form '{draft.NoForm}' sudah digunakan.");
        }
    }

    private static async Task RunAsync(Work work, Kind kind, CashDraft draft, string userId, string workstation, int? versi)
    {
        var edit = versi is not null;
        var isOut = kind.Code == "KK";
        var date = draft.TglForm.Date;
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.Pihak.Length > 0, isOut ? "Dibayar kepada belum diisi." : "Diterima dari belum diisi.");
        Require(draft.Items.Count > 0, "Akun belum diisi.");

        var company = await ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);

        foreach (var item in draft.Items)
        {
            Require(await work.Row("SELECT Kode FROM tbakun WHERE Kode=@kode AND IFNULL(bMaster,'0')='0'", new() { ["kode"] = item.KodeAkun }) is not null,
                $"Akun '{item.KodeAkun}' tidak bisa dipakai.");
            Require(item.Jumlah > 0 && item.Jumlah == Math.Round(item.Jumlah, 2), "Jumlah harus lebih dari nol, paling banyak 2 desimal.");
            Require(item.Prorata is >= 0 and <= 999 && (isOut || item.Prorata == 0), "Prorata harus 0 sampai 999 bulan.");
        }
        var total = draft.Items.Sum(i => i.Jumlah);
        var hasSecond = !string.IsNullOrEmpty(draft.KodeKas2) || draft.Jumlah2 != 0;
        Require(draft.Jumlah1 > 0 && draft.Jumlah2 >= 0 && draft.Jumlah1 + draft.Jumlah2 == total,
            "Jumlah dari rekening kas harus sama dengan total akun.");
        foreach (var cash in hasSecond ? new[] { draft.KodeKas1, draft.KodeKas2 ?? "" } : [draft.KodeKas1])
        {
            Require(await work.Row("SELECT Kode FROM tbakun WHERE Kode=@kode AND IFNULL(bMaster,'0')='0' AND bRekeningKas='1'", new() { ["kode"] = cash }) is not null,
                "Rekening kas belum diisi atau tidak valid.");
            Require(cash != Text(company["KodeAkunBG"]), "Pembayaran dengan giro belum didukung.");
        }
        Require(!hasSecond || draft.Jumlah2 > 0, "Jumlah rekening kas kedua belum diisi.");
        var deferred = Text(company["KodeAkunDPPemasok"]);
        Require(deferred != "" || draft.Items.All(i => i.Prorata == 0), "Akun Biaya Dibayar di Muka belum diatur, prorata tidak bisa dipakai.");

        var beforeLog = "";
        if (edit)
        {
            var (header, current) = await ReadEditableAsync(work, kind);
            Require(current == versi, ChangedByOther);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
            beforeLog = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{Summary(kind, header)}";
            await work.Run($"DELETE FROM {kind.Table}_item WHERE NoForm=@noForm");
        }
        else
        {
            Require(await work.Row($"SELECT NoForm FROM {kind.Table} WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
            await work.Run($"INSERT INTO {kind.Table} (NoForm, TglForm, bCetak) VALUES (@noForm, @tgl, '0')",
                new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }

        await work.Run($"""
            UPDATE {kind.Table} SET TglForm=@tgl, NoPrefix='', {kind.Party}=@pihak, KodeMU=@mu, KursMU=1, KursInfo='', TotalNET=@total,
              Catatan=@catatan, KodeAkunVia1=@via1, KodeAkunVia2=@via2, KodeAkunSaldo=NULL, JumlahVia1=@jumlah1, JumlahVia2=@jumlah2, JumlahSaldo=0
            WHERE NoForm=@noForm
            """,
            new()
            {
                ["noForm"] = draft.NoForm, ["tgl"] = date, ["pihak"] = draft.Pihak, ["mu"] = company["KodeMU"], ["total"] = total,
                ["catatan"] = draft.Catatan, ["via1"] = draft.KodeKas1, ["via2"] = hasSecond ? draft.KodeKas2 : null,
                ["jumlah1"] = draft.Jumlah1, ["jumlah2"] = draft.Jumlah2,
            });

        var extraColumn = isOut ? ", Prorata" : "";
        var extraValue = isOut ? ", @prorata" : "";
        for (var i = 0; i < draft.Items.Count; i++)
        {
            var item = draft.Items[i];
            await work.Run($"""
                INSERT INTO {kind.Table}_item (NoForm, NoItem, KodeAkun, Keterangan, Jumlah{extraColumn})
                VALUES (@noForm, @no, @akun, @keterangan, @jumlah{extraValue})
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["akun"] = item.KodeAkun, ["keterangan"] = item.Keterangan,
                    ["jumlah"] = item.Jumlah, ["prorata"] = item.Prorata,
                });
        }

        await WriteJournalAsync(work, kind, draft, date, deferred);
        await work.Run($"INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('{kind.Code}', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1");

        var summary = Summary(kind, (await work.Row($"SELECT * FROM {kind.Table} WHERE NoForm=@noForm"))!);
        if (edit) await LogAsync(work, kind, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
        else await LogAsync(work, kind, userId, workstation, "BARU", date, summary, "");
    }

    /// <summary>
    /// Kas keluar: debet akun biaya, kredit rekening kas. Kas masuk sebaliknya. Baris prorata ditampung dulu di
    /// Biaya Dibayar di Muka, lalu dibebankan per bulan lewat jurnal KK/nomor/001 dan seterusnya.
    /// </summary>
    private static async Task WriteJournalAsync(Work work, Kind kind, CashDraft draft, DateTime date, string deferred)
    {
        await DeleteJournalAsync(work, kind);
        var journal = $"{kind.Code}/{draft.NoForm}";
        var cash = new List<(string Account, decimal Amount)> { (draft.KodeKas1, draft.Jumlah1) };
        if (draft.Jumlah2 != 0) cash.Add((draft.KodeKas2!, draft.Jumlah2));

        var lines = new List<Posting>();
        if (kind.Code == "KK")
        {
            lines.AddRange(draft.Items.Where(i => i.Prorata == 0).Select(i => new Posting(i.KodeAkun, i.Keterangan, i.Jumlah, 0)));
            var later = draft.Items.Where(i => i.Prorata > 0).Sum(i => i.Jumlah);
            if (later != 0) lines.Add(new Posting(deferred, "Biaya Dibayar di Muka", later, 0));
            lines.AddRange(cash.Select(c => new Posting(c.Account, "", 0, c.Amount)));
        }
        else
        {
            lines.AddRange(cash.Select(c => new Posting(c.Account, "", c.Amount, 0)));
            lines.AddRange(draft.Items.Select(i => new Posting(i.KodeAkun, i.Keterangan, 0, i.Jumlah)));
        }
        await InsertJournalAsync(work, journal, date, lines);

        var months = draft.Items.Count == 0 ? 0 : draft.Items.Max(i => i.Prorata);
        for (var month = 1; month <= months; month++)
        {
            var portion = draft.Items.Where(i => i.Prorata >= month).Select(i =>
            {
                var monthly = Math.Round(i.Jumlah / i.Prorata, 2, MidpointRounding.AwayFromZero);
                var amount = month < i.Prorata ? monthly : i.Jumlah - (i.Prorata - 1) * monthly;
                return new Posting(i.KodeAkun, $"{i.Keterangan} [Prorata {month}/{i.Prorata}]", amount, 0);
            }).ToList();
            portion.Add(new Posting(deferred, "", 0, portion.Sum(p => p.Debit)));
            await InsertJournalAsync(work, $"{journal}/{month:000}", date.AddMonths(month - 1), portion);
        }
    }

    private static async Task InsertJournalAsync(Work work, string journal, DateTime date, List<Posting> lines)
    {
        var debit = lines.Sum(l => l.Debit);
        var credit = lines.Sum(l => l.Credit);
        await work.Run("""
            INSERT INTO tbju (NoForm, TglForm, TotalDebet, TotalKredit, TotalDebetIDR, TotalKreditIDR, bAuto)
            VALUES (@jurnal, @tglJurnal, @debet, @kredit, @debet, @kredit, '1')
            """, new() { ["jurnal"] = journal, ["tglJurnal"] = date, ["debet"] = debit, ["kredit"] = credit });
        for (var i = 0; i < lines.Count; i++)
        {
            await work.Run("""
                INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
                VALUES (@jurnal, @no, @akun, @keterangan, @debet, @kredit, @debet, @kredit)
                """,
                new()
                {
                    ["jurnal"] = journal, ["no"] = i + 1, ["akun"] = lines[i].Account, ["keterangan"] = lines[i].Note,
                    ["debet"] = lines[i].Debit, ["kredit"] = lines[i].Credit,
                });
        }
    }

    private static Task DeleteJournalAsync(Work work, Kind kind) => work.Run(
        "DELETE FROM tbju WHERE NoForm=@jurnal OR NoForm LIKE CONCAT(@jurnal,'/%')",
        new() { ["jurnal"] = $"{kind.Code}/{work.Parameters["noForm"]}" });

    private static async Task<(Dictionary<string, object> Header, int Versi)> ReadEditableAsync(Work work, Kind kind)
    {
        var header = await work.Row($"SELECT * FROM {kind.Table} WHERE NoForm=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Transaksi tidak ditemukan.");
        var company = await ReadCompanyAsync(work);
        var linked = kind.Code == "KK"
            ? "OR IFNULL(KodeAset,'')<>'' OR IFNULL(NoFormFB,'')<>'' OR IFNULL(NoFormTB,'')<>''"
            : "";
        Require(Text(header["NoPrefix"]) == "" && Text(header["KodeMU"]) == Text(company["KodeMU"]) && Number(header["JumlahSaldo"]) == 0
                && Text(header["KodeAkunVia1"]) != Text(company["KodeAkunBG"]) && Text(header["KodeAkunVia2"]) != Text(company["KodeAkunBG"])
                && await work.Row($"SELECT NoItem FROM {kind.Table}_item WHERE NoForm=@noForm AND (IFNULL(KodeDivisi,'')<>'' {linked}) LIMIT 1") is null,
            "Transaksi ini memakai fitur yang belum didukung; ubah atau hapus lewat TokoPro lama.");

        var version = await work.Row($"SELECT Versi FROM tbversiform WHERE TipeForm='{kind.Code}' AND NoForm=@noForm");
        return (header, version is null ? 0 : (int)Number(version["Versi"]));
    }

    private static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work) =>
        await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");

    /// <summary>"Pihak|total" seperti yang dicatat TokoPro.</summary>
    private static string Summary(Kind kind, Dictionary<string, object> header) =>
        $"{Text(header[kind.Party]).Replace("\r\n", ", ").Replace("\n", ", ")}|{Number(header["TotalNET"]).ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"))}";

    private static Task LogAsync(Work work, Kind kind, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["form"] = kind.LogType, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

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
