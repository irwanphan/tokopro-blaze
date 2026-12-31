using System.Globalization;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

public sealed record AcquisitionDraft(
    string Kode, string Nama, string Jenis, string Merk, string Tipe, string SN, string Operator, string Catatan,
    string NoRef, DateTime TglPerolehan, string KodePemasok, decimal HargaBeli, decimal NilaiPengakuan,
    string KodeAkunAset, string KodeAkunAkumulasi, string KodeAkunBiaya, string KodeAkunSelisih,
    string Metode, int MasaPakai, string Posting, int Tanggal, int Bulan, bool MulaiBerikutnya,
    bool AdaNilaiSisa, decimal NilaiSisa, string Via1, decimal Jumlah1, string Via2, decimal Jumlah2);
public sealed record AcquisitionOptions(List<CashAccount> Akun, List<CashAccount> Kas, List<CashAccount> Pemasok);
/// <param name="Terkunci">Alasan aset tidak bisa dihapus dari web; kosong kalau bisa.</param>
public sealed record StoredAcquisition(AcquisitionDraft Draft, string Terkunci);

/// <summary>
/// Perolehan Aset (frmAsetTambah): data aset, jadwal penyusutan, jurnal TA/ dan SA/, serta log.
/// Belum didukung: ubah, pajak, mata uang asing, giro/DP/overpay, kembalian, dan cabang.
/// </summary>
public sealed partial class LegacyMySqlAssetWriter(string connectionString)
{
    private const string LogType = "Perolehan Aset";

    public async Task<AcquisitionOptions> OptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        async Task<List<CashAccount>> Read(string sql) =>
            (await work.Rows(sql)).Select(r => new CashAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList();
        return new AcquisitionOptions(
            await Read("SELECT Kode, Nama FROM tbakun WHERE IFNULL(bMaster,'0')='0' ORDER BY Kode"),
            await Read("SELECT Kode, Nama FROM tbakun WHERE IFNULL(bMaster,'0')='0' AND bRekeningKas='1' AND Init_KodeMU=(SELECT KodeMU FROM tbumum LIMIT 1) ORDER BY Kode"),
            await Read("SELECT Kode, Nama FROM tbpemasok ORDER BY Nama"));
    }

    public async Task<StoredAcquisition?> ReadAsync(string kode, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, kode, cancellationToken);
        var row = await work.Row("SELECT a.*, DATE_FORMAT(a.T_TglRef,'%Y-%m-%d') Tgl FROM tbaset a WHERE a.Kode=@noForm");
        if (row is null)
        {
            return null;
        }

        var draft = new AcquisitionDraft(
            Text(row["Kode"]), Text(row["Nama"]), Text(row["Jenis"]), Text(row["Merk"]), Text(row["Tipe"]), Text(row["SN"]), Text(row["Operator"]), Text(row["Catatan"]),
            Text(row["T_NoRef"]), DateTime.ParseExact(Text(row["Tgl"]), "yyyy-MM-dd", CultureInfo.InvariantCulture), Text(row["T_KodePemasok"]),
            Number(row["T_HargaBeli"]), Number(row["T_NilaiAset"]), Text(row["KodeAkunAset"]), Text(row["KodeAkunAkumulasi"]), Text(row["KodeAkunBiaya"]),
            Text(row["T_KodeAkunSelisih"]), Text(row["MetodeSusut"]), (int)Number(row["MasaPakai"]), Text(row["PostingSusut"]),
            (int)Number(row["SusutPerTgl"]), (int)Number(row["SusutPerBln"]), Text(row["SusutMulai"]) == "1", Text(row["HitungResidu"]) == "1",
            Number(row["NilaiResidu"]), Text(row["T_KodeAkunVia1"]), Number(row["T_JumlahVia1"]), Text(row["T_KodeAkunVia2"]), Number(row["T_JumlahVia2"]));
        return new StoredAcquisition(draft, await LockedAsync(work, row));
    }

    public async Task SaveNewAsync(AcquisitionDraft d, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        d = d with
        {
            Kode = d.Kode.Trim(), Nama = d.Nama.Trim(), Jenis = d.Jenis.Trim(), Merk = d.Merk.Trim(), Tipe = d.Tipe.Trim(),
            SN = d.SN.Trim(), Operator = d.Operator.Trim(), NoRef = d.NoRef.Trim(), Catatan = d.Catatan.Trim(), TglPerolehan = d.TglPerolehan.Date,
        };
        var depreciates = d.Metode != "TP";

        Require(d.Kode != "" && d.Kode.Length <= 90, "Kode belum diisi.");
        Require(!d.Kode.Contains('/'), "Kode tidak boleh memakai '/'.");
        Require(d.Nama != "", "Nama belum diisi.");
        Require(d.Metode is "GL" or "ST" or "TP", "Metode Penyusutan belum diisi.");
        Require(d.HargaBeli >= 0, "Harga Beli tidak boleh minus.");
        Require(d.NilaiPengakuan > 0, "Nilai Pengakuan harus lebih dari 0.");
        if (depreciates)
        {
            Require(d.Posting is "B" or "T", "Posting Per belum diisi.");
            Require(d.Tanggal is >= 1 and <= 32, "Per Tanggal (Penyusutan) belum diisi.");
            Require(d.Bulan is >= 1 and <= 12, "Per Tanggal (Bulan Penyusutan) belum diisi.");
            Require(d.MasaPakai is >= 1 and <= 100, "Masa Pakai harus 1 sampai 100 tahun.");
            Require(!d.AdaNilaiSisa || (d.NilaiSisa >= 0 && d.NilaiSisa < d.NilaiPengakuan), "Nilai sisa harus di bawah Nilai Pengakuan.");
        }

        Require(d.Jumlah1 >= 0 && d.Jumlah2 >= 0, "Jumlah bayar tidak boleh minus.");
        Require(d.Jumlah1 == 0 || d.Via1 != "", "Rekening belum diisi.");
        Require(d.Jumlah2 == 0 || d.Via2 != "", "Rekening belum diisi.");
        Require(d.Jumlah1 + d.Jumlah2 <= d.HargaBeli, "Pembayaran melebihi Harga Beli; kembalian hanya bisa dicatat lewat TokoPro lama.");

        await using var work = await Work.OpenAsync(connectionString, d.Kode, cancellationToken);
        var company = await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, d.TglPerolehan);
        Require(await work.Row("SELECT Kode FROM tbaset WHERE Kode=@noForm") is null, $"Kode '{d.Kode}' sudah digunakan.");

        var supplier = await work.Row("SELECT KodeAkunHutang FROM tbpemasok WHERE Kode=@kode", new() { ["kode"] = d.KodePemasok });
        Require(supplier is not null, $"Pemasok '{d.KodePemasok}' tidak ditemukan.");
        var payable = Text(supplier!["KodeAkunHutang"]);
        var owed = d.HargaBeli - d.Jumlah1 - d.Jumlah2;
        Require(owed == 0 || payable != "", "Pemasok ini belum punya akun hutang.");

        async Task RequireAccount(string kode, string label, bool cash = false) =>
            Require(await work.Row($"SELECT Kode FROM tbakun WHERE Kode=@kode AND IFNULL(bMaster,'0')='0'{(cash ? " AND bRekeningKas='1' AND Init_KodeMU=@mu" : "")}",
                    cash ? new() { ["kode"] = kode, ["mu"] = company["KodeMU"] } : new() { ["kode"] = kode }) is not null,
                $"{label} belum diisi atau tidak bisa dipakai.");

        await RequireAccount(d.KodeAkunAset, "Akun Aset");
        if (depreciates)
        {
            await RequireAccount(d.KodeAkunAkumulasi, "Akun Akumulasi Penyusutan");
            await RequireAccount(d.KodeAkunBiaya, "Akun Biaya Penyusutan");
        }

        var difference = d.HargaBeli - d.NilaiPengakuan;
        if (difference != 0 || d.KodeAkunSelisih != "")
        {
            await RequireAccount(d.KodeAkunSelisih, "Akun Selisih");
        }

        if (d.Via1 != "") await RequireAccount(d.Via1, "Rekening bayar", cash: true);
        if (d.Via2 != "") await RequireAccount(d.Via2, "Rekening bayar", cash: true);

        var percent = !depreciates ? 0 : (d.Metode == "GL" ? 100m : 200m) / d.MasaPakai;
        var residual = depreciates && d.AdaNilaiSisa ? d.NilaiSisa : 0;
        object? Optional(string value) => value == "" ? null : value;

        await work.Run("""
            INSERT INTO tbaset (Kode, Nama, Jenis, Merk, Tipe, SN, Operator, KodeAkunAset, KodeAkunAkumulasi, KodeAkunBiaya,
              MetodeSusut, MasaPakai, PersentaseSusut, SusutPerTgl, SusutPerBln, PostingSusut, SusutMulai, HitungResidu, NilaiResidu, Catatan, bAsetAwal,
              T_NoRef, T_TglRef, K_TglRef, T_KodePemasok, T_KodeMU, T_KursMU, T_KursInfo, T_HargaBeli, T_NilaiAset,
              T_KodeAkunSelisih, T_bLunas, T_KodeAkunVia1, T_KodeAkunVia2, T_KodeAkunSaldo,
              T_JumlahVia1, T_JumlahVia2, T_JumlahSaldo, T_JumlahOverpay, K_Status,
              T_KodePajak1, T_NilaiPajak1, T_KodePajak2, T_NilaiPajak2, NamaRetribusi, TglRetribusi, BlnRetribusi)
            VALUES (@noForm, @nama, @jenis, @merk, @tipe, @sn, @operator, @aset, @akumulasi, @biaya,
              @metode, @masa, @persen, @pertgl, @perbln, @posting, @mulai, @hitung, @residu, @catatan, '0',
              @noref, @tgl, '9999-12-31', @pemasok, @mu, 1, '', @harga, @nilai,
              @selisih, @lunas, @via1, @via2, NULL,
              @jumlah1, @jumlah2, 0, 0, '',
              NULL, 0, NULL, 0, '', 0, 0)
            """,
            new()
            {
                ["noForm"] = d.Kode, ["nama"] = d.Nama, ["jenis"] = d.Jenis, ["merk"] = d.Merk, ["tipe"] = d.Tipe, ["sn"] = d.SN,
                ["operator"] = d.Operator, ["aset"] = d.KodeAkunAset,
                ["akumulasi"] = depreciates ? d.KodeAkunAkumulasi : null, ["biaya"] = depreciates ? d.KodeAkunBiaya : null,
                ["metode"] = d.Metode, ["masa"] = depreciates ? d.MasaPakai : 0, ["persen"] = percent,
                ["pertgl"] = depreciates ? d.Tanggal.ToString(CultureInfo.InvariantCulture) : "",
                ["perbln"] = depreciates ? d.Bulan.ToString(CultureInfo.InvariantCulture) : "",
                ["posting"] = depreciates ? d.Posting : "", ["mulai"] = depreciates ? (d.MulaiBerikutnya ? "1" : "0") : "",
                ["hitung"] = depreciates && d.AdaNilaiSisa ? "1" : "0", ["residu"] = residual, ["catatan"] = d.Catatan,
                ["noref"] = d.NoRef, ["tgl"] = d.TglPerolehan, ["pemasok"] = d.KodePemasok, ["mu"] = company["KodeMU"],
                ["harga"] = d.HargaBeli, ["nilai"] = d.NilaiPengakuan, ["selisih"] = Optional(d.KodeAkunSelisih),
                ["lunas"] = owed > 0 ? "0" : "1", ["via1"] = Optional(d.Via1), ["via2"] = Optional(d.Via2),
                ["jumlah1"] = d.Jumlah1, ["jumlah2"] = d.Jumlah2,
            });

        // Jurnal perolehan. Nomor baris 2 selalu terpakai oleh selisih, sekalipun nol, seperti desktop.
        var lines = new List<(int No, string Akun, decimal Amount)> { (1, d.KodeAkunAset, d.NilaiPengakuan) };
        if (difference != 0) lines.Add((2, d.KodeAkunSelisih, difference));
        var no = 2;
        if (owed > 0) lines.Add((++no, payable, -owed));
        if (d.Jumlah1 != 0) lines.Add((++no, d.Via1, -d.Jumlah1));
        if (d.Jumlah2 != 0) lines.Add((++no, d.Via2, -d.Jumlah2));
        await JournalAsync(work, $"TA/{d.Kode}", d.TglPerolehan, lines);

        await ScheduleAsync(work, company, d.Kode, new AssetTerms(d.Metode, d.TglPerolehan, d.NilaiPengakuan, d.MasaPakai, percent, residual,
            d.Posting, d.Tanggal, d.Bulan, d.MulaiBerikutnya), d.KodeAkunBiaya, d.KodeAkunAkumulasi);

        await LogAsync(work, userId, workstation, "BARU", d.TglPerolehan, d.Kode);

        try
        {
            await work.CommitAsync();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new PurchaseRejectedException($"Kode '{d.Kode}' sudah digunakan.");
        }
    }

    public async Task DeleteAsync(string kode, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, kode, cancellationToken);
        var row = await work.Row("SELECT a.*, DATE_FORMAT(a.T_TglRef,'%Y-%m-%d') Tgl FROM tbaset a WHERE a.Kode=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Aset tidak ditemukan.");
        var locked = await LockedAsync(work, row);
        Require(locked == "", locked);
        var date = DateTime.ParseExact(Text(row["Tgl"]), "yyyy-MM-dd", CultureInfo.InvariantCulture);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work,
            await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan."), date);

        await work.Run("UPDATE tbbg SET TipeFormOUT='', NoFormOUT='', Kepada='' WHERE TipeFormOUT='TA' AND NoFormOUT=@noForm");
        foreach (var table in new[] { "tblunasbeli", "tbfakturbeli", "tbservispemasok" })
        {
            await work.Run($"UPDATE {table} SET TipeFormUseOverpay='', NoFormUseOverpay='' WHERE TipeFormUseOverpay='TA' AND NoFormUseOverpay=@noForm");
        }

        await work.Run("UPDATE tbaset SET T_TipeFormUseOverpay='', T_NoFormUseOverpay='' WHERE T_TipeFormUseOverpay='TA' AND T_NoFormUseOverpay=@noForm");
        await work.Run("UPDATE tbdp SET TipeFormUseDP='', NoFormUseDP='' WHERE TipeFormUseDP='TA' AND NoFormUseDP=@noForm");
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('TA/',@noForm)");
        await DeleteScheduleJournalsAsync(work, kode);
        await work.Run("DELETE FROM tbaset WHERE Kode=@noForm");
        await work.Run("DELETE FROM tbfakturpajak WHERE NoForm=@noForm AND TipeForm='TA'");
        await LogAsync(work, userId, workstation, "HAPUS", date, Text(row["Kode"]));
        await work.CommitAsync();
    }

    private static Task DeleteScheduleJournalsAsync(Work work, string kode) =>
        work.Run("DELETE FROM tbju WHERE NoForm LIKE @pola",
            new() { ["pola"] = "SA/" + kode.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "/%" });

    /// <summary>Tulis ulang jadwal penyusutan dan jurnal SA/ satu aset (fDEPR).</summary>
    private static async Task ScheduleAsync(Work work, Dictionary<string, object> company, string kode, AssetTerms terms, string expense, string accumulated)
    {
        await work.Run("DELETE FROM tbasetsusut WHERE KodeAset=@noForm");
        await DeleteScheduleJournalsAsync(work, kode);
        var start = Convert.ToDateTime(company["dtStartingPeriod"], CultureInfo.InvariantCulture).Date;
        foreach (var line in AssetSchedule.Build(terms))
        {
            var opening = line.Tgl < start;
            await work.Run("INSERT INTO tbasetsusut (KodeAset, NoSusut, TglSusut, JumlahSusut, JumlahSisa, bSusutAwal) VALUES (@noForm, @no, @tgl, @jumlah, @sisa, @awal)",
                new() { ["noForm"] = kode, ["no"] = line.No, ["tgl"] = line.Tgl, ["jumlah"] = line.Jumlah, ["sisa"] = line.Sisa, ["awal"] = opening ? "1" : "0" });
            if (!opening)
            {
                await JournalAsync(work, $"SA/{kode}/{line.No:000}", line.Tgl, [(1, expense, line.Jumlah), (2, accumulated, -line.Jumlah)]);
            }
        }
    }

    /// <summary>
    /// Bagian aset di Setting Periode setelah Starting Period berubah: tandai ulang susut awal, lalu susun lagi
    /// jurnal susut aset awal yang jatuh mulai tanggal itu.
    /// </summary>
    internal static async Task RepostDepreciationAsync(Work work, DateTime start)
    {
        var values = new Dictionary<string, object?> { ["mulai"] = start };
        await work.Run("UPDATE tbasetsusut SET bSusutAwal='0'");
        await work.Run("UPDATE tbasetsusut SET bSusutAwal='1' WHERE TglSusut<@mulai", values);
        // Semua jurnal susut aset awal dibuang, termasuk yang seluruh susutnya kini sebelum Starting Period.
        foreach (var asset in await work.Rows("SELECT Kode, KodeAkunBiaya, KodeAkunAkumulasi FROM tbaset WHERE bAsetAwal='1' ORDER BY Kode"))
        {
            var kode = Text(asset["Kode"]);
            await DeleteScheduleJournalsAsync(work, kode);
            var lines = await work.Rows("SELECT NoSusut, TglSusut, JumlahSusut FROM tbasetsusut WHERE KodeAset=@kode AND TglSusut>=@mulai ORDER BY NoSusut",
                new() { ["kode"] = kode, ["mulai"] = start });
            foreach (var line in lines)
            {
                var amount = Number(line["JumlahSusut"]);
                await JournalAsync(work, $"SA/{kode}/{(int)Number(line["NoSusut"]):000}", Convert.ToDateTime(line["TglSusut"], CultureInfo.InvariantCulture),
                    [(1, Text(asset["KodeAkunBiaya"]), amount), (2, Text(asset["KodeAkunAkumulasi"]), -amount)]);
            }
        }
    }

    private static async Task<string> LockedAsync(Work work, Dictionary<string, object> row)
    {
        if (Text(row["bAsetAwal"]) == "1") return "Tidak dapat hapus: ini Aset Awal, harus lewat form Aset Awal.";
        if (Text(row["K_Status"]) != "") return "Tidak dapat hapus: aset sudah dilepas.";
        if (Text(row["T_NoFormUseOverpay"]) != "") return $"Tidak dapat hapus: sudah digunakan {Text(row["T_NoFormUseOverpay"])}.";
        var paid = await work.Row("SELECT NoForm FROM tblunasbeli_item WHERE TipeForm='TA' AND KodeAset=@noForm LIMIT 1");
        return paid is null ? "" : $"Tidak dapat hapus: sudah digunakan {Text(paid["NoForm"])}.";
    }

    /// <summary>Jumlah positif = debet, negatif = kredit.</summary>
    private static async Task JournalAsync(Work work, string journal, DateTime date, IReadOnlyList<(int No, string Akun, decimal Amount)> lines)
    {
        var total = lines.Where(l => l.Amount > 0).Sum(l => l.Amount);
        await work.Run("DELETE FROM tbju WHERE NoForm=@jurnal", new() { ["jurnal"] = journal });
        await work.Run("""
            INSERT INTO tbju (NoForm, TglForm, TotalDebet, TotalKredit, TotalDebetIDR, TotalKreditIDR, bAuto)
            VALUES (@jurnal, @tgl, @total, @total, @total, @total, '1')
            """, new() { ["jurnal"] = journal, ["tgl"] = date, ["total"] = total });
        foreach (var (no, account, amount) in lines)
        {
            await work.Run("""
                INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR)
                VALUES (@jurnal, @no, @akun, '', @debet, @kredit, @debet, @kredit)
                """,
                new() { ["jurnal"] = journal, ["no"] = no, ["akun"] = account, ["debet"] = Math.Max(amount, 0), ["kredit"] = Math.Max(-amount, 0) });
        }
    }

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string form = LogType) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, '')
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["form"] = form, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before });

    private static string Text(object value) => value is null or DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is null or DBNull ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new PurchaseRejectedException(message);
    }
}
