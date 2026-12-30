using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record OpeningInvoiceDraft(
    string NoForm, DateTime Tanggal, int Termin, string KodeSyaratBayar, string KodeSalesman, string NotaPemasok, decimal Total);
/// <param name="Terkunci">Alasan baris tidak bisa diubah atau dihapus.</param>
public sealed record OpeningInvoice(OpeningInvoiceDraft Draft, string Terkunci);
public sealed record OpeningTerm(string Kode, string Nama, int Hari);
public sealed record OpeningInvoiceList(
    DateTime AwalPeriode, List<CashAccount> Pihak, List<OpeningTerm> Syarat, List<CashAccount> Salesman, List<OpeningInvoice> Rows);

/// <summary>
/// Piutang Awal dan Hutang Awal (fPiutangAwal, fHutangAwal): faktur sebelum Starting Period, per pelanggan atau pemasok.
/// Simpan dan hapus menyusun ulang jurnal saldo awal. Belum didukung: cabang dan mata uang asing.
/// </summary>
public sealed class LegacyMySqlOpeningInvoiceWriter(string connectionString)
{
    private sealed record Side(string Table, string Party, string PartyTable, string Flag, string Type, string Log,
        string Payments, string Returns, string ReturnColumn, string NoteColumn, string NoteType);

    private static readonly Side Receivable = new("tbfakturjual", "KodePelanggan", "tbpelanggan", "bPiutangAwal", "FJ", "Piutang Awal",
        "tblunasjual_item", "tbreturjual", "FJ_Teretur", "CN_NoFJ", "CN");
    private static readonly Side Payable = new("tbfakturbeli", "KodePemasok", "tbpemasok", "bHutangAwal", "FB", "Hutang Awal",
        "tblunasbeli_item", "tbreturbeli", "FB_Teretur", "DN_NoFB", "DN");

    public async Task<OpeningInvoiceList> ListAsync(bool payable, string party, CancellationToken cancellationToken = default)
    {
        var side = payable ? Payable : Receivable;
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        var rows = new List<OpeningInvoice>();
        var note = payable ? "t.NotaPemasok" : "''";
        var salesman = payable ? "''" : "t.KodeSalesman";
        foreach (var r in await work.Rows($"""
            SELECT t.NoForm, DATE_FORMAT(t.TglForm,'%Y-%m-%d') Tgl, t.Termin, t.KodeSB, {salesman} Salesman, {note} Nota, t.TotalNET, t.bLunas, t.TipeForm
            FROM {side.Table} t WHERE t.{side.Flag}='1' AND t.{side.Party}=@pihak ORDER BY t.TipeForm, t.NoForm
            """, new() { ["pihak"] = party }))
        {
            var draft = new OpeningInvoiceDraft(Text(r["NoForm"]), DateTime.ParseExact(Text(r["Tgl"]), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                (int)Number(r["Termin"]), Text(r["KodeSB"]), Text(r["Salesman"]), Text(r["Nota"]), Number(r["TotalNET"]));
            rows.Add(new OpeningInvoice(draft, await LockedAsync(work, side, draft.NoForm, Text(r["bLunas"]), Text(r["TipeForm"]))));
        }

        async Task<List<CashAccount>> Read(string sql) =>
            (await work.Rows(sql)).Select(r => new CashAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList();
        return new OpeningInvoiceList(
            Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture).Date,
            await Read($"SELECT Kode, Nama FROM {side.PartyTable} ORDER BY Nama"),
            (await work.Rows("SELECT Kode, HariJT FROM tbsyaratbayar ORDER BY Kode"))
                .Select(r => new OpeningTerm(Text(r["Kode"]), Text(r["Kode"]), (int)Number(r["HariJT"]))).ToList(),
            await Read("SELECT Kode, Nama FROM tbsalesman ORDER BY Nama"),
            rows);
    }

    /// <param name="original">Nomor faktur yang diubah; kosong untuk faktur baru.</param>
    public async Task SaveAsync(bool payable, string party, OpeningInvoiceDraft d, string original, string userId, string workstation,
        CancellationToken cancellationToken = default)
    {
        var side = payable ? Payable : Receivable;
        d = d with { NoForm = d.NoForm.Trim(), NotaPemasok = d.NotaPemasok.Trim(), Tanggal = d.Tanggal.Date };
        Require(d.NoForm != "" && d.NoForm.Length <= 50, "No Faktur belum diisi.");
        Require(d.Total > 0, "Total harus lebih dari 0.");
        Require(d.Termin >= 0, "Termin tidak boleh minus.");

        await using var work = await Work.OpenAsync(connectionString, d.NoForm, cancellationToken);
        var company = await LegacyMySqlAssetWriter.OpeningCompanyAsync(work);
        var start = Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture).Date;
        Require(d.Tanggal < start, $"Tanggal harus sebelum Starting Period {start:dd/MM/yyyy}.");
        Require(await work.Row($"SELECT Kode FROM {side.PartyTable} WHERE Kode=@kode", new() { ["kode"] = party }) is not null,
            payable ? "Pemasok belum dipilih." : "Pelanggan belum dipilih.");

        var before = await TotalAsync(work, side, party);
        if (original != "")
        {
            await RemoveAsync(work, side, party, original);
        }

        Require(await work.Row($"SELECT NoForm FROM {side.Table} WHERE NoForm=@noForm") is null, $"No Faktur '{d.NoForm}' sudah digunakan.");

        if (payable)
        {
            await work.Run("INSERT INTO tbfakturbeli (NoForm, NotaPemasok, TglForm, bHutangAwal, bCetak, TipeFormUseOverpay, NoFormUseOverpay) VALUES (@noForm, @nota, @tgl, '1', '0', '', '')",
                new() { ["noForm"] = d.NoForm, ["nota"] = d.NotaPemasok, ["tgl"] = d.Tanggal });
        }
        else
        {
            await work.Run("INSERT INTO tbfakturjual (NoForm, TglForm, TglKembali, bPiutangAwal, bCetak, TipeFormUseOverpay, NoFormUseOverpay, bPromosi) VALUES (@noForm, @tgl, NULL, '1', '0', '', '', '0')",
                new() { ["noForm"] = d.NoForm, ["tgl"] = d.Tanggal });
        }

        var own = payable
            ? "TglPemasok=TglForm, KodePemasok=@pihak, MemprosesPB='', MemprosesTB='', MemprosesKN='',"
            : "KodePelanggan=@pihak, AlamatTujuan='', KodeSalesman=@salesman, MemprosesPO='', MemprosesKB='', MemprosesKN='',";
        await work.Run($"""
            UPDATE {side.Table} SET {own} Termin=@termin, JatuhTempo=DATE_ADD(@tgl, INTERVAL @termin DAY), KodeSB=@sb,
              DiskonSB=IFNULL((SELECT @total-fDiskon(@total, s.Diskon) FROM tbsyaratbayar s WHERE s.Kode=@sb), 0),
              TglDiskonSB=DATE_ADD(@tgl, INTERVAL IFNULL((SELECT s.HariDiskon FROM tbsyaratbayar s WHERE s.Kode=@sb), 0) DAY),
              KodeGudang=NULL, KodeJasaKirim=NULL, TipeKirim='', StatusKirim='', KodeMU=@mu, KursMU=1, KursInfo='',
              SubTotal=@total, Diskon2='0', TotalDiskon2=0, KodePajak=NULL, PersenPajak='0', bInclusive='0', DPP=0, TotalPajak=0,
              BiayaKirim=0, TotalNET=@total, TotalJenis='', TotalQty='', Catatan='', TipeForm='{side.Type}', TipePilih='',
              KodeAkunVia1=NULL, KodeAkunVia2=NULL, KodeAkunSaldo=NULL, JumlahVia1=0, JumlahVia2=0, JumlahSaldo=0
            WHERE NoForm=@noForm
            """,
            new()
            {
                ["noForm"] = d.NoForm, ["pihak"] = party, ["tgl"] = d.Tanggal, ["termin"] = d.Termin, ["total"] = d.Total,
                ["sb"] = d.KodeSyaratBayar == "" ? null : d.KodeSyaratBayar, ["salesman"] = d.KodeSalesman == "" ? null : d.KodeSalesman,
                ["mu"] = company["KodeMU"],
            });

        await FinishAsync(work, company, side, party, before, userId, workstation);
    }

    public async Task DeleteAsync(bool payable, string party, string noForm, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        var side = payable ? Payable : Receivable;
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var company = await LegacyMySqlAssetWriter.OpeningCompanyAsync(work);
        var before = await TotalAsync(work, side, party);
        await RemoveAsync(work, side, party, noForm);
        await FinishAsync(work, company, side, party, before, userId, workstation);
    }

    private static async Task<decimal> TotalAsync(Work work, Side side, string party) =>
        Number((await work.Row($"SELECT IFNULL(SUM(TotalNET*KursMU),0) N FROM {side.Table} WHERE {side.Flag}='1' AND {side.Party}=@pihak",
            new() { ["pihak"] = party }))!["N"]);

    private static async Task<string> LockedAsync(Work work, Side side, string noForm, string paid, string type)
    {
        if (type != side.Type) return "Jenis dokumen ini hanya bisa diubah di TokoPro lama.";
        var tagged = side == Receivable ? "UNION ALL SELECT NoForm FROM tbtagihjual_item WHERE TipeForm='FJ' AND NoFaktur=@faktur" : "";
        var used = await work.Row($"""
            SELECT NoForm FROM {side.Payments} WHERE NoFaktur=@faktur
            UNION ALL SELECT NoForm FROM {side.Returns} WHERE {side.ReturnColumn}=@faktur
            UNION ALL SELECT NoForm FROM {side.Table} WHERE {side.NoteColumn}=@faktur AND TipeForm='{side.NoteType}'
            {tagged} LIMIT 1
            """, new() { ["faktur"] = noForm });
        if (used is not null) return $"Sudah digunakan {Text(used["NoForm"])}.";
        return paid == "1" ? "Faktur sudah lunas." : "";
    }

    private static async Task RemoveAsync(Work work, Side side, string party, string noForm)
    {
        var row = await work.Row($"SELECT bLunas, TipeForm FROM {side.Table} WHERE NoForm=@faktur AND {side.Flag}='1' AND {side.Party}=@pihak FOR UPDATE",
            new() { ["faktur"] = noForm, ["pihak"] = party }) ?? throw new PurchaseRejectedException("Faktur saldo awal tidak ditemukan.");
        var locked = await LockedAsync(work, side, noForm, Text(row["bLunas"]), Text(row["TipeForm"]));
        Require(locked == "", locked);
        await work.Run($"DELETE FROM {side.Table} WHERE NoForm=@faktur", new() { ["faktur"] = noForm });
    }

    private static async Task FinishAsync(Work work, Dictionary<string, object> company, Side side, string party, decimal before,
        string userId, string workstation)
    {
        await LegacyMySqlAssetWriter.OpeningJournalAsync(work, company);
        var after = await TotalAsync(work, side, party);
        var id = CultureInfo.GetCultureInfo("id-ID");
        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, @pihak, 'PERSIAPAN', CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new()
            {
                ["user"] = userId, ["komputer"] = workstation, ["form"] = side.Log, ["pihak"] = party,
                ["awal"] = before.ToString("N0", id), ["akhir"] = after.ToString("N0", id),
            });
        await work.CommitAsync();
    }

    private static string Text(object value) => value is null or DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";

    private static decimal Number(object value) => value is null or DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new PurchaseRejectedException(message);
    }
}
