using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record OpeningAssetDraft(
    string Kode, string Nama, string Metode, int MasaPakai, string Posting, int Tanggal, int Bulan, bool MulaiBerikutnya,
    bool AdaNilaiSisa, decimal NilaiSisa, string KodeAkunAset, string KodeAkunAkumulasi, string KodeAkunBiaya,
    string NoRef, DateTime TglPerolehan, string KodePemasok, decimal HargaBeli, decimal NilaiPengakuan, string Catatan,
    string Jenis = "", string Merk = "", string Tipe = "", string SN = "", string Operator = "");
/// <param name="Terkunci">Alasan baris tidak bisa diubah atau dihapus.</param>
public sealed record OpeningAsset(OpeningAssetDraft Draft, decimal Penyusutan, string Terkunci);
public sealed record OpeningAssetList(DateTime AwalPeriode, List<OpeningAsset> Rows, List<CashAccount> Akun, List<CashAccount> Pemasok);

/// <summary>
/// Aset Awal (fAsetAwal): aset yang dimiliki sebelum Starting Period. Setiap simpan atau hapus menyusun ulang
/// jurnal saldo awal --HISTBALANCE-- seperti PostingSaldoAwal. Belum didukung: cabang, mata uang asing, retribusi.
/// </summary>
public sealed partial class LegacyMySqlAssetWriter
{
    private const string OpeningLog = "Aset Awal";

    public async Task<OpeningAssetList> OpeningListAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        var rows = new List<OpeningAsset>();
        foreach (var r in await work.Rows("""
            SELECT a.*, DATE_FORMAT(a.T_TglRef,'%Y-%m-%d') Tgl,
              (SELECT IFNULL(SUM(s.JumlahSusut),0) FROM tbasetsusut s WHERE s.KodeAset=a.Kode AND s.bSusutAwal='1') Susut
            FROM tbaset a WHERE a.bAsetAwal='1' ORDER BY a.Kode
            """))
        {
            var draft = new OpeningAssetDraft(
                Text(r["Kode"]), Text(r["Nama"]), Text(r["MetodeSusut"]), (int)Number(r["MasaPakai"]), Text(r["PostingSusut"]),
                Whole(r["SusutPerTgl"]), Whole(r["SusutPerBln"]), Text(r["SusutMulai"]) == "1", Text(r["HitungResidu"]) == "1",
                Number(r["NilaiResidu"]), Text(r["KodeAkunAset"]), Text(r["KodeAkunAkumulasi"]), Text(r["KodeAkunBiaya"]),
                Text(r["T_NoRef"]), DateTime.ParseExact(Text(r["Tgl"]), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                Text(r["T_KodePemasok"]), Number(r["T_HargaBeli"]), Number(r["T_NilaiAset"]), Text(r["Catatan"]),
                Text(r["Jenis"]), Text(r["Merk"]), Text(r["Tipe"]), Text(r["SN"]), Text(r["Operator"]));
            rows.Add(new OpeningAsset(draft, Number(r["Susut"]), await OpeningLockedAsync(work, Text(r["Kode"]), Text(r["K_Status"]))));
        }

        async Task<List<CashAccount>> Read(string sql) =>
            (await work.Rows(sql)).Select(r => new CashAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList();
        return new OpeningAssetList(
            Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture).Date,
            rows,
            await Read("SELECT Kode, Nama FROM tbakun WHERE IFNULL(bMaster,'0')='0' ORDER BY Kode"),
            await Read("SELECT Kode, Nama FROM tbpemasok ORDER BY Nama"));
    }

    /// <param name="original">Kode baris yang diubah; kosong untuk aset baru.</param>
    public async Task SaveOpeningAsync(OpeningAssetDraft d, string original, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        d = d with { Kode = d.Kode.Trim(), Nama = d.Nama.Trim(), NoRef = d.NoRef.Trim(), Catatan = d.Catatan.Trim(), TglPerolehan = d.TglPerolehan.Date,
            Jenis = d.Jenis.Trim(), Merk = d.Merk.Trim(), Tipe = d.Tipe.Trim(), SN = d.SN.Trim(), Operator = d.Operator.Trim() };
        var depreciates = d.Metode != "TP";
        Require(d.Kode != "" && d.Kode.Length <= 90, "Kode belum diisi.");
        Require(!d.Kode.Contains('/'), "Kode tidak boleh memakai '/'.");
        Require(d.Nama != "", "Nama belum diisi.");
        Require(d.Metode is "GL" or "ST" or "TP", "Metode Penyusutan belum diisi.");
        Require(d.HargaBeli >= 0, "Saldo Hutang tidak boleh minus.");
        Require(d.NilaiPengakuan > 0, "Nilai Pengakuan harus lebih dari 0.");
        if (depreciates)
        {
            Require(d.Posting is "B" or "T", "Posting Per belum diisi.");
            Require(d.Tanggal is >= 1 and <= 32, "Per Tanggal (Penyusutan) belum diisi.");
            Require(d.Posting == "B" || d.Bulan is >= 1 and <= 12, "Per Tanggal (Bulan Penyusutan) belum diisi.");
            Require(d.MasaPakai is >= 1 and <= 100, "Masa Pakai harus 1 sampai 100 tahun.");
            Require(!d.AdaNilaiSisa || (d.NilaiSisa >= 0 && d.NilaiSisa < d.NilaiPengakuan), "Nilai sisa harus di bawah Nilai Pengakuan.");
        }

        await using var work = await Work.OpenAsync(connectionString, d.Kode, cancellationToken);
        var company = await OpeningCompanyAsync(work);
        var start = Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture).Date;
        Require(d.TglPerolehan < start, $"Tgl Ref harus sebelum Starting Period {start:dd/MM/yyyy}.");
        Require(await work.Row("SELECT Kode FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = d.KodePemasok }) is not null, "Pemasok belum diisi atau tidak ditemukan.");

        async Task RequireAccount(string kode, string label) =>
            Require(await work.Row("SELECT Kode FROM tbakun WHERE Kode=@kode AND IFNULL(bMaster,'0')='0'", new() { ["kode"] = kode }) is not null,
                $"{label} belum diisi atau tidak bisa dipakai.");
        await RequireAccount(d.KodeAkunAset, "Akun Aset");
        await RequireAccount(d.KodeAkunAkumulasi, "Akun Akumulasi Penyusutan");
        await RequireAccount(d.KodeAkunBiaya, "Akun Biaya Penyusutan");

        var before = await OpeningTotalAsync(work);
        if (original != "")
        {
            await RemoveOpeningAsync(work, original);
        }

        Require(await work.Row("SELECT Kode FROM tbaset WHERE Kode=@noForm") is null, $"Kode '{d.Kode}' sudah digunakan.");
        var percent = !depreciates ? 0 : (d.Metode == "GL" ? 100m : 200m) / d.MasaPakai;
        var residual = depreciates && d.AdaNilaiSisa ? d.NilaiSisa : 0;
        await work.Run("""
            INSERT INTO tbaset (Kode, Nama, KodeAkunAset, KodeAkunAkumulasi, KodeAkunBiaya, MetodeSusut, MasaPakai, PersentaseSusut,
              SusutPerTgl, SusutPerBln, PostingSusut, SusutMulai, HitungResidu, NilaiResidu, Catatan, bAsetAwal,
              T_NoRef, T_TglRef, K_TglRef, T_KodePemasok, T_KodeMU, T_KursMU, T_KursInfo, T_HargaBeli, T_NilaiAset,
              T_KodeAkunSelisih, T_bLunas, T_KodeAkunVia1, T_KodeAkunVia2, T_KodeAkunSaldo,
              T_JumlahVia1, T_JumlahVia2, T_JumlahSaldo, T_JumlahOverpay, K_Status, NamaRetribusi, TglRetribusi, BlnRetribusi,
              Jenis, Merk, Tipe, SN, Operator)
            VALUES (@noForm, @nama, @aset, @akumulasi, @biaya, @metode, @masa, @persen,
              @pertgl, @perbln, @posting, @mulai, @hitung, @residu, @catatan, '1',
              @noref, @tgl, '9999-12-31', @pemasok, @mu, 1, '', @harga, @nilai,
              NULL, @lunas, NULL, NULL, NULL,
              0, 0, 0, 0, '', '', 0, 0,
              @jenis, @merk, @tipe, @sn, @operator)
            """,
            new()
            {
                ["noForm"] = d.Kode, ["nama"] = d.Nama, ["jenis"] = d.Jenis, ["merk"] = d.Merk, ["tipe"] = d.Tipe, ["sn"] = d.SN,
                ["operator"] = d.Operator, ["aset"] = d.KodeAkunAset, ["akumulasi"] = d.KodeAkunAkumulasi, ["biaya"] = d.KodeAkunBiaya,
                ["metode"] = d.Metode, ["masa"] = depreciates ? d.MasaPakai : 0, ["persen"] = percent,
                ["pertgl"] = depreciates ? d.Tanggal.ToString(CultureInfo.InvariantCulture) : "",
                ["perbln"] = depreciates && d.Posting == "T" ? d.Bulan.ToString(CultureInfo.InvariantCulture) : "",
                ["posting"] = depreciates ? d.Posting : "", ["mulai"] = depreciates ? (d.MulaiBerikutnya ? "1" : "0") : "",
                ["hitung"] = !depreciates || d.AdaNilaiSisa ? "1" : "0", ["residu"] = residual, ["catatan"] = d.Catatan,
                ["noref"] = d.NoRef, ["tgl"] = d.TglPerolehan, ["pemasok"] = d.KodePemasok, ["mu"] = company["KodeMU"],
                ["harga"] = d.HargaBeli, ["nilai"] = d.NilaiPengakuan, ["lunas"] = d.HargaBeli > 0 ? "0" : "1",
            });

        if (depreciates)
        {
            await ScheduleAsync(work, company, d.Kode, new AssetTerms(d.Metode, d.TglPerolehan, d.NilaiPengakuan, d.MasaPakai, percent, residual,
                d.Posting, d.Tanggal, d.Bulan, d.MulaiBerikutnya), d.KodeAkunBiaya, d.KodeAkunAkumulasi);
        }

        await FinishOpeningAsync(work, company, before, userId, workstation);
    }

    public async Task DeleteOpeningAsync(string kode, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, kode, cancellationToken);
        var company = await OpeningCompanyAsync(work);
        var before = await OpeningTotalAsync(work);
        await RemoveOpeningAsync(work, kode);
        await FinishOpeningAsync(work, company, before, userId, workstation);
    }

    internal static async Task<Dictionary<string, object>> OpeningCompanyAsync(Work work)
    {
        var company = await work.Row("SELECT * FROM tbumum LIMIT 1 FOR UPDATE") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        Require(Text(company["PindahDB_Dari"]) == "", "Database ini hasil pindah database; saldo awal tidak bisa diubah.");
        Require(!Text(company["SettingLain"]).Contains("|bPakaiCabang|"), "Saldo awal untuk perusahaan bercabang belum didukung di web.");
        return company;
    }

    private static async Task<decimal> OpeningTotalAsync(Work work) =>
        Number((await work.Row("SELECT IFNULL(SUM(T_NilaiAset),0) N FROM tbaset WHERE bAsetAwal='1'"))!["N"]);

    private static async Task<string> OpeningLockedAsync(Work work, string kode, string status)
    {
        if (status != "") return "Aset sudah dilepas.";
        var used = await work.Row("""
            SELECT NoForm FROM tblunasbeli_item WHERE TipeForm='TA' AND KodeAset=@kode
            UNION ALL SELECT NoForm FROM tbitemused_item WHERE KodeAset=@kode LIMIT 1
            """, new() { ["kode"] = kode });
        return used is null ? "" : $"Sudah digunakan {Text(used["NoForm"])}.";
    }

    private static async Task RemoveOpeningAsync(Work work, string kode)
    {
        var row = await work.Row("SELECT bAsetAwal, K_Status FROM tbaset WHERE Kode=@kode FOR UPDATE", new() { ["kode"] = kode })
            ?? throw new PurchaseRejectedException("Aset tidak ditemukan.");
        Require(Text(row["bAsetAwal"]) == "1", "Aset ini bukan aset awal.");
        var locked = await OpeningLockedAsync(work, kode, Text(row["K_Status"]));
        Require(locked == "", locked);
        await work.Run("DELETE FROM tbasetsusut WHERE KodeAset=@kode", new() { ["kode"] = kode });
        await DeleteScheduleJournalsAsync(work, kode);
        await work.Run("DELETE FROM tbaset WHERE Kode=@kode", new() { ["kode"] = kode });
    }

    private async Task FinishOpeningAsync(Work work, Dictionary<string, object> company, decimal before, string userId, string workstation)
    {
        await OpeningJournalAsync(work, company);
        var after = await OpeningTotalAsync(work);
        var id = CultureInfo.GetCultureInfo("id-ID");
        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, @form, 'PERSIAPAN', CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["form"] = OpeningLog, ["awal"] = before == 0 ? "" : before.ToString("N0", id), ["akhir"] = after.ToString("N0", id) });
        await work.CommitAsync();
    }

    // PostingSaldoAwal (modMain) tanpa cabang. Urutan dan jumlah pernyataan menentukan NoItem, jangan digabung.
    private static readonly string[] OpeningJournal =
    [
        "DELETE FROM tbju WHERE NoForm='HISTBALANCE'",
        "DELETE FROM tbju WHERE NoForm='--HISTBALANCE--'",
        "DELETE FROM tbju WHERE NoForm='/HISTBALANCE'",
        "DELETE FROM tbju WHERE NoForm='--/HISTBALANCE--'",
        "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('--HISTBALANCE--', @awal, '1')",
        "SET @no:=0",
        "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) SELECT '--HISTBALANCE--', (@no:=@no+1), Kode, CONCAT('Kas Awal: ',Nama), Init_SaldoAwal, 0, Init_SaldoAwalIDR, 0 FROM tbakun WHERE bRekeningKas='1' AND Init_SaldoAwalIDR<>0",
        "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) SELECT '--HISTBALANCE--', (@no:=@no+1), tbpelanggan.KodeAkunPiutang, CONCAT('Piutang Awal: ',tbakun.Nama), IFNULL(SUM(tbt.TotalNET*tbt.KursMU),0), 0, IFNULL(SUM(tbt.TotalNET*tbt.KursMU),0), 0 FROM tbfakturjual AS tbt, tbpelanggan, tbakun WHERE tbt.KodePelanggan=tbpelanggan.Kode AND tbpelanggan.KodeAkunPiutang=tbakun.Kode AND tbt.bPiutangAwal='1' GROUP BY tbpelanggan.KodeAkunPiutang HAVING IFNULL(SUM(tbt.TotalNET),0)<>0",
        "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) SELECT '--HISTBALANCE--', (@no:=@no+1), tbpemasok.KodeAkunHutang, CONCAT('Hutang Awal: ',tbakun.Nama), 0, IFNULL(SUM(tbt.TotalNET*tbt.KursMU),0), 0, IFNULL(SUM(tbt.TotalNET*tbt.KursMU),0) FROM tbfakturbeli AS tbt, tbpemasok, tbakun WHERE tbt.KodePemasok=tbpemasok.Kode AND tbpemasok.KodeAkunHutang=tbakun.Kode AND tbt.bHutangAwal='1' GROUP BY tbpemasok.KodeAkunHutang HAVING IFNULL(SUM(tbt.TotalNET),0)<>0",
        "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) SELECT '--HISTBALANCE--', (@no:=@no+1), tbbarang.KodeAkunInventori, CONCAT('Stok Awal: ',tbakun.Nama), IFNULL(SUM(tbqty.Init_JumlahHargaIDR),0), 0, IFNULL(SUM(tbqty.Init_JumlahHargaIDR),0), 0 FROM tbqty LEFT JOIN tbgudang ON tbqty.KodeGudang=tbgudang.Kode, tbbarang, tbakun WHERE tbqty.KodeBarang=tbbarang.Kode AND tbbarang.KodeAkunInventori=tbakun.Kode GROUP BY tbbarang.KodeAkunInventori HAVING IFNULL(SUM(tbqty.Init_JumlahHargaIDR),0)<>0",
        "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) SELECT '--HISTBALANCE--', (@no:=@no+1), @hist, 'Giro Awal', IFNULL(SUM(Jumlah*KursIN),0), 0, IFNULL(SUM(Jumlah*KursIN),0), 0 FROM tbbg WHERE bGiroAwal='1' AND (KodeAkunDari IS NOT NULL AND KodeAkunTuju IS NULL AND Kepada<>'') HAVING IFNULL(SUM(Jumlah*KursIN),0)<>0",
        "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) SELECT '--HISTBALANCE--', (@no:=@no+1), @bg, 'Giro Awal', IFNULL(SUM(Jumlah*KursIN),0), 0, IFNULL(SUM(Jumlah*KursIN),0), 0 FROM tbbg WHERE bGiroAwal='1' AND NOT (KodeAkunDari IS NOT NULL AND KodeAkunTuju IS NULL AND Kepada<>'') HAVING IFNULL(SUM(Jumlah*KursIN),0)<>0",
        "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) SELECT '--HISTBALANCE--', (@no:=@no+1), @hutangbg, 'Giro Awal', 0, IFNULL(SUM(Jumlah*KursIN),0), 0, IFNULL(SUM(Jumlah*KursIN),0) FROM tbbg WHERE bGiroAwal='1' AND KodeAkunDari IS NOT NULL HAVING IFNULL(SUM(Jumlah*KursIN),0)<>0",
        "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) SELECT '--HISTBALANCE--', (@no:=@no+1), tbaset.KodeAkunAset, CONCAT('Aset Awal: ',tbakun.Nama), IFNULL(SUM(tbaset.T_NilaiAset),0), 0, IFNULL(SUM(tbaset.T_NilaiAset),0), 0 FROM tbaset, tbakun WHERE tbaset.KodeAkunAset=tbakun.Kode AND tbaset.bAsetAwal='1' GROUP BY tbaset.KodeAkunAset HAVING IFNULL(SUM(tbaset.T_NilaiAset),0)<>0",
        "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) SELECT '--HISTBALANCE--', (@no:=@no+1), tbaset.KodeAkunAkumulasi, CONCAT('Akumulasi Penyusutan Awal: ',tbakun.Nama), 0, IFNULL(SUM(tbasetsusut.JumlahSusut),0), 0, IFNULL(SUM(tbasetsusut.JumlahSusut),0) AS TotalSusut FROM tbaset, tbasetsusut, tbakun WHERE tbaset.KodeAkunAkumulasi=tbakun.Kode AND tbaset.Kode=tbasetsusut.KodeAset AND tbaset.bAsetAwal='1' AND tbasetsusut.bSusutAwal='1' GROUP BY tbaset.KodeAkunAkumulasi HAVING TotalSusut<>0",
        "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) SELECT '--HISTBALANCE--', (@no:=@no+1), tbpemasok.KodeAkunHutang, CONCAT('Hutang Aset Awal: ',tbakun.Nama), 0, IFNULL(SUM(tbaset.T_HargaBeli),0), 0, IFNULL(SUM(tbaset.T_HargaBeli),0) FROM tbaset, tbpemasok, tbakun WHERE tbaset.T_KodePemasok=tbpemasok.Kode AND tbpemasok.KodeAkunHutang=tbakun.Kode AND tbaset.bAsetAwal='1' GROUP BY tbpemasok.KodeAkunHutang HAVING IFNULL(SUM(tbaset.T_HargaBeli),0)<>0",
        "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) SELECT '--HISTBALANCE--', (@no:=@no+1), tbakun.Kode, tbakun.Nama, 0, (SELECT IFNULL(SUM(Debet-Kredit),0) FROM tbju_item WHERE NoForm='--HISTBALANCE--'), 0, (SELECT IFNULL(SUM(DebetIDR-KreditIDR),0) FROM tbju_item WHERE NoForm='--HISTBALANCE--') FROM tbakun WHERE tbakun.Kode=@hist",
        "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='--HISTBALANCE--' AND Debet<0",
        "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='--HISTBALANCE--' AND Kredit<0",
        "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='--HISTBALANCE--' AND DebetIDR<0",
        "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='--HISTBALANCE--' AND KreditIDR<0",
        "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) WHERE tbju.NoForm='--HISTBALANCE--'",
        "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='--HISTBALANCE--'",
    ];

    internal static async Task OpeningJournalAsync(Work work, Dictionary<string, object> company)
    {
        var values = new Dictionary<string, object?>
        {
            ["awal"] = company["dtStartingPeriod"], ["hist"] = company["KodeAkunHistoricalBalance"],
            ["bg"] = company["KodeAkunBG"], ["hutangbg"] = company["KodeAkunHutangBG"],
        };
        foreach (var sql in OpeningJournal)
        {
            await work.Run(sql, values);
        }
    }
}
