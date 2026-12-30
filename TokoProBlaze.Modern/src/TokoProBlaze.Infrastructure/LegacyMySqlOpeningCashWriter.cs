using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record OpeningCash(string Kode, string Nama, decimal SaldoAwal);
public sealed record OpeningGiroDraft(
    string NamaBank, string NoGiro, decimal Jumlah, DateTime JatuhTempo, DateTime TglTerbit, string Dari, string Kepada);
/// <param name="Terkunci">Alasan giro tidak bisa diubah atau dihapus.</param>
public sealed record OpeningGiro(string NoForm, OpeningGiroDraft Draft, string Terkunci);
public sealed record OpeningGiroList(DateTime AwalPeriode, List<OpeningGiro> Rows, List<string> Akun);

/// <summary>
/// Kas Awal (fKasAwal) dan Giro Awal (fBGAwal). Simpan menyusun ulang jurnal saldo awal.
/// Belum didukung: cabang dan mata uang asing.
/// </summary>
public sealed class LegacyMySqlOpeningCashWriter(string connectionString)
{
    private static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");

    public async Task<List<OpeningCash>> CashAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await work.Rows("SELECT Kode, Nama, Init_SaldoAwal FROM tbakun WHERE bRekeningKas='1' AND bMaster='0' ORDER BY Kode"))
            .Select(r => new OpeningCash(Text(r["Kode"]), Text(r["Nama"]), Number(r["Init_SaldoAwal"]))).ToList();
    }

    public async Task SaveCashAsync(List<OpeningCash> changes, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await LegacyMySqlAssetWriter.OpeningCompanyAsync(work);
        foreach (var change in changes)
        {
            var row = await work.Row("SELECT Nama, Init_SaldoAwal, Init_KodeMU FROM tbakun WHERE Kode=@kode AND bRekeningKas='1' AND bMaster='0' FOR UPDATE",
                new() { ["kode"] = change.Kode }) ?? throw new PurchaseRejectedException($"Akun kas '{change.Kode}' tidak ditemukan.");
            Require(Text(row["Init_KodeMU"]) is "" || Text(row["Init_KodeMU"]) == Text(company["KodeMU"]),
                $"Akun {change.Kode} memakai mata uang asing, ubah di TokoPro lama.");
            var before = Number(row["Init_SaldoAwal"]);
            if (before == change.SaldoAwal) continue;

            await work.Run("UPDATE tbakun SET Init_KodeMU=@mu, Init_Kurs=1, Init_SaldoAwal=@saldo, Init_SaldoAwalIDR=@saldo WHERE Kode=@kode",
                new() { ["mu"] = company["KodeMU"], ["saldo"] = change.SaldoAwal, ["kode"] = change.Kode });
            await LogAsync(work, userId, workstation, "Kas Awal", $"{change.Kode}: {Text(row["Nama"])}",
                before.ToString("N0", Id), change.SaldoAwal.ToString("N0", Id));
        }

        await FinishAsync(work, company);
    }

    public async Task<OpeningGiroList> GiroAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await work.Row("SELECT dtStartingPeriod FROM tbumum LIMIT 1")
            ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        var rows = (await work.Rows("""
            SELECT g.NoForm, g.NamaBank, g.NoBG, g.Jumlah, DATE_FORMAT(g.JatuhTempo,'%Y-%m-%d') Tempo, DATE_FORMAT(g.TglTerbit,'%Y-%m-%d') Terbit,
                   IFNULL(a.Nama, g.Dari) Dari, IFNULL(t.Nama, g.Kepada) Kepada, g.bCair, g.bTolak, g.NoFormOUT
            FROM tbbg g LEFT JOIN tbakun a ON g.KodeAkunDari=a.Kode LEFT JOIN tbakun t ON g.KodeAkunTuju=t.Kode
            WHERE g.bGiroAwal='1' ORDER BY g.NoForm
            """))
            .Select(r => new OpeningGiro(Text(r["NoForm"]),
                new OpeningGiroDraft(Text(r["NamaBank"]), Text(r["NoBG"]), Number(r["Jumlah"]), Date(r["Tempo"]), Date(r["Terbit"]),
                    Text(r["Dari"]), Text(r["Kepada"])),
                Locked(r)))
            .ToList();
        var accounts = (await work.Rows("SELECT Nama FROM tbakun WHERE bRekeningKas='1' AND bMaster='0' ORDER BY Kode"))
            .Select(r => Text(r["Nama"])).ToList();
        return new OpeningGiroList(Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture).Date, rows, accounts);
    }

    /// <param name="original">NoForm giro yang diubah; kosong untuk giro baru.</param>
    public async Task SaveGiroAsync(OpeningGiroDraft d, string original, string userId, string workstation,
        CancellationToken cancellationToken = default)
    {
        d = d with { NamaBank = d.NamaBank.Trim(), NoGiro = d.NoGiro.Trim(), Dari = d.Dari.Trim(), Kepada = d.Kepada.Trim() };
        Require(d.NamaBank != "", "Nama Bank belum diisi.");
        Require(d.NoGiro != "", "No Giro belum diisi.");
        Require(d.Jumlah > 0, "Jumlah harus lebih dari 0.");
        Require(d.Dari != "", "Dari Rek / Diterima Dari belum diisi.");

        await using var work = await Work.OpenAsync(connectionString, original, cancellationToken);
        var company = await LegacyMySqlAssetWriter.OpeningCompanyAsync(work);
        var start = Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture).Date;
        Require(d.TglTerbit.Date < start, $"Tgl Terbit harus sebelum Starting Period {start:dd/MM/yyyy}.");

        var noForm = original;
        var before = "0";
        if (original != "")
        {
            before = (await RemoveAsync(work, original)).ToString("N0", Id);
        }
        else
        {
            var last = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm,15) AS UNSIGNED)),0) N FROM tbbg WHERE NoForm LIKE '0000000000000-%'");
            noForm = $"0000000000000-{Number(last!["N"]) + 1:0000}";
        }

        var (fromCode, from) = await AccountAsync(work, d.Dari);
        var (toCode, to) = await AccountAsync(work, d.Kepada);
        await work.Run("""
            INSERT INTO tbbg (NoForm, NamaBank, NoBG, KodeMU, Jumlah, JatuhTempo, TglTerbit, TglKliring, TglCair, KodeAkunDari, KodeAkunTuju,
              Dari, Kepada, KursIN, KursOUT, TipeFormIN, TipeFormOUT, NoFormIN, NoFormOUT, Catatan, bGiroAwal, bCetak)
            VALUES (@noForm, @bank, @giro, @mu, @jumlah, @tempo, @terbit, @tempo, @tempo, @dariKode, @tujuKode, @dari, @kepada,
              1, 1, '', '', '', '', '', '1', '0')
            """,
            new()
            {
                ["noForm"] = noForm, ["bank"] = d.NamaBank, ["giro"] = d.NoGiro, ["mu"] = company["KodeMU"], ["jumlah"] = d.Jumlah,
                ["tempo"] = d.JatuhTempo.Date, ["terbit"] = d.TglTerbit.Date, ["dariKode"] = fromCode, ["tujuKode"] = toCode,
                ["dari"] = from, ["kepada"] = to,
            });
        await LogAsync(work, userId, workstation, "Giro Awal", $"{d.NamaBank} {d.NoGiro}", before, d.Jumlah.ToString("N0", Id));
        await FinishAsync(work, company);
    }

    public async Task DeleteGiroAsync(string noForm, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var company = await LegacyMySqlAssetWriter.OpeningCompanyAsync(work);
        var row = await work.Row("SELECT NamaBank, NoBG FROM tbbg WHERE NoForm=@no", new() { ["no"] = noForm });
        var amount = await RemoveAsync(work, noForm);
        await LogAsync(work, userId, workstation, "Giro Awal", $"{Text(row!["NamaBank"])} {Text(row["NoBG"])}", amount.ToString("N0", Id), "0");
        await FinishAsync(work, company);
    }

    /// <returns>Jumlah giro yang dihapus.</returns>
    private static async Task<decimal> RemoveAsync(Work work, string noForm)
    {
        var row = await work.Row("SELECT Jumlah, bCair, bTolak, NoFormOUT FROM tbbg WHERE NoForm=@no AND bGiroAwal='1' FOR UPDATE",
            new() { ["no"] = noForm }) ?? throw new PurchaseRejectedException("Giro awal tidak ditemukan.");
        Require(Locked(row) == "", Locked(row));
        await work.Run("DELETE FROM tbju WHERE NoForm IN (CONCAT('BG/BG/',@no), CONCAT('BG/BG/DT/',@no), CONCAT('BG/BG/KT/',@no))",
            new() { ["no"] = noForm });
        await work.Run("DELETE FROM tbbg WHERE NoForm=@no", new() { ["no"] = noForm });
        return Number(row["Jumlah"]);
    }

    private static string Locked(Dictionary<string, object> row) =>
        Text(row["bCair"]) == "1" ? "Giro sudah cair."
        : Text(row["bTolak"]) == "1" ? "Giro sudah ditolak."
        : Text(row["NoFormOUT"]) != "" ? $"Sudah digunakan {Text(row["NoFormOUT"])}."
        : "";

    /// <summary>Nama akun kas menjadi kode + nama; selain itu disimpan sebagai teks bebas.</summary>
    private static async Task<(string?, string)> AccountAsync(Work work, string name)
    {
        var row = await work.Row("SELECT Kode, Nama FROM tbakun WHERE Nama=@nama LIMIT 1", new() { ["nama"] = name });
        return row is null ? (null, name) : (Text(row["Kode"]), $"{Text(row["Kode"])}\r\n{Text(row["Nama"])}");
    }

    private static async Task LogAsync(Work work, string userId, string workstation, string form, string number, string before, string after) =>
        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, @no, 'PERSIAPAN', CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["form"] = form, ["no"] = number, ["awal"] = before, ["akhir"] = after });

    private static async Task FinishAsync(Work work, Dictionary<string, object> company)
    {
        await LegacyMySqlAssetWriter.OpeningJournalAsync(work, company);
        await work.CommitAsync();
    }

    private static string Text(object value) => value is null or DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";

    private static decimal Number(object value) => value is null or DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    private static DateTime Date(object value) => DateTime.ParseExact(Text(value), "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new PurchaseRejectedException(message);
    }
}
