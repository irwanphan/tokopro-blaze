using System.Globalization;

namespace TokoProBlaze.Infrastructure;

public sealed record DisposalDraft(
    string Kode, string Status, DateTime TglPelepasan, string NoRef, string KodePelanggan, decimal HargaJual,
    string KodeAkunSelisih, string KodeAkunBiaya, string Via1, decimal Jumlah1, string Via2, decimal Jumlah2);
/// <param name="Draft">Pelepasan yang tersimpan; null kalau aset belum dilepas.</param>
/// <param name="Terkunci">Alasan pelepasan tidak bisa dihapus dari web.</param>
public sealed record DisposalView(string Kode, string Nama, decimal NilaiPengakuan, decimal NilaiBuku, DisposalDraft? Draft, string Terkunci);
public sealed record DisposalOptions(List<CashAccount> Aset, List<CashAccount> Akun, List<CashAccount> Kas, List<CashAccount> Pelanggan);

/// <summary>
/// Pelepasan Aset (frmAsetKurang): kolom K_ pada aset, jadwal dipotong di tanggal pelepasan, jurnal KA/, dan log.
/// Belum didukung: ubah, giro/DP/overpay, kartu EDC, kembalian, mata uang asing, dan cabang.
/// </summary>
public sealed partial class LegacyMySqlAssetWriter
{
    private const string DisposalLog = "Pelepasan Aset";

    public async Task<DisposalOptions> DisposalOptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        async Task<List<CashAccount>> Read(string sql) =>
            (await work.Rows(sql)).Select(r => new CashAccount(Text(r["Kode"]), Text(r["Nama"]))).ToList();
        return new DisposalOptions(
            await Read("SELECT Kode, Nama FROM tbaset ORDER BY Kode"),
            await Read("SELECT Kode, Nama FROM tbakun WHERE IFNULL(bMaster,'0')='0' ORDER BY Kode"),
            await Read("SELECT Kode, Nama FROM tbakun WHERE IFNULL(bMaster,'0')='0' AND bRekeningKas='1' AND Init_KodeMU=(SELECT KodeMU FROM tbumum LIMIT 1) AND Kode NOT IN (SELECT IFNULL(KodeAkunBG,'') FROM tbumum UNION SELECT IFNULL(KodeAkunOverpayPelanggan,'') FROM tbumum UNION SELECT IFNULL(KodeAkunDPPelanggan,'') FROM tbumum) ORDER BY Kode"),
            await Read("SELECT Kode, Nama FROM tbpelanggan ORDER BY Nama"));
    }

    public async Task<DisposalView?> ViewDisposalAsync(string kode, DateTime tanggal, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, kode, cancellationToken);
        var row = await work.Row("SELECT a.*, DATE_FORMAT(a.K_TglRef,'%Y-%m-%d') Lepas FROM tbaset a WHERE a.Kode=@noForm");
        if (row is null)
        {
            return null;
        }

        var released = Text(row["K_Status"]) != "";
        var draft = !released ? null : new DisposalDraft(
            Text(row["Kode"]), Text(row["K_Status"]), DateTime.ParseExact(Text(row["Lepas"]), "yyyy-MM-dd", CultureInfo.InvariantCulture),
            Text(row["K_NoRef"]), Text(row["K_KodePelanggan"]), Number(row["K_HargaJual"]), Text(row["K_KodeAkunSelisih"]), Text(row["K_KodeAkunBiaya"]),
            Text(row["K_KodeAkunVia1"]), Number(row["K_JumlahVia1"]), Text(row["K_KodeAkunVia2"]), Number(row["K_JumlahVia2"]));
        var book = released ? Number(row["K_NilaiBuku"]) : await BookValueAsync(work, Number(row["T_NilaiAset"]), tanggal.Date);
        return new DisposalView(Text(row["Kode"]), Text(row["Nama"]), Number(row["T_NilaiAset"]), book, draft,
            released ? await DisposalLockedAsync(work, row) : "");
    }

    public async Task SaveDisposalAsync(DisposalDraft d, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        var sold = d.Status == "J";
        d = d with
        {
            NoRef = d.NoRef.Trim(), TglPelepasan = d.TglPelepasan.Date,
            KodePelanggan = sold ? d.KodePelanggan : "", HargaJual = sold ? d.HargaJual : 0, KodeAkunSelisih = sold ? d.KodeAkunSelisih : "",
            KodeAkunBiaya = sold ? "" : d.KodeAkunBiaya,
            Via1 = sold ? d.Via1 : "", Jumlah1 = sold ? d.Jumlah1 : 0, Via2 = sold ? d.Via2 : "", Jumlah2 = sold ? d.Jumlah2 : 0,
        };
        Require(d.Status is "J" or "R" or "H" or "K" or "T", "Status pelepasan belum diisi.");
        Require(d.HargaJual >= 0, "Harga Jual tidak boleh minus.");
        Require(d.Jumlah1 >= 0 && d.Jumlah2 >= 0, "Jumlah bayar tidak boleh minus.");
        Require(d.Jumlah1 == 0 || d.Via1 != "", "Rekening belum diisi.");
        Require(d.Jumlah2 == 0 || d.Via2 != "", "Rekening belum diisi.");
        Require(d.Jumlah1 + d.Jumlah2 <= d.HargaJual, "Pembayaran melebihi Harga Jual; kembalian hanya bisa dicatat lewat TokoPro lama.");

        await using var work = await Work.OpenAsync(connectionString, d.Kode, cancellationToken);
        var company = await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        var asset = await work.Row("SELECT a.*, DATE_FORMAT(a.T_TglRef,'%Y-%m-%d') Tgl FROM tbaset a WHERE a.Kode=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Aset tidak ditemukan.");
        Require(Text(asset["K_Status"]) == "", "Aset ini sudah dilepas.");
        var bought = DateTime.ParseExact(Text(asset["Tgl"]), "yyyy-MM-dd", CultureInfo.InvariantCulture);
        Require(d.TglPelepasan >= bought, "Tanggal pelepasan sebelum tanggal perolehan.");
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, d.TglPelepasan);

        var cost = Number(asset["T_NilaiAset"]);
        var book = await BookValueAsync(work, cost, d.TglPelepasan);

        async Task RequireAccount(string kode, string label, bool cash = false) =>
            Require(await work.Row($"SELECT Kode FROM tbakun WHERE Kode=@kode AND IFNULL(bMaster,'0')='0'{(cash ? " AND bRekeningKas='1' AND Init_KodeMU=@mu" : "")}",
                    cash ? new() { ["kode"] = kode, ["mu"] = company["KodeMU"] } : new() { ["kode"] = kode }) is not null,
                $"{label} belum diisi atau tidak bisa dipakai.");

        var receivable = "";
        var owed = d.HargaJual - d.Jumlah1 - d.Jumlah2;
        if (sold)
        {
            var customer = await work.Row("SELECT KodeAkunPiutang FROM tbpelanggan WHERE Kode=@kode", new() { ["kode"] = d.KodePelanggan });
            Require(customer is not null, "Pelanggan belum diisi atau tidak ditemukan.");
            receivable = Text(customer!["KodeAkunPiutang"]);
            Require(owed == 0 || receivable != "", "Pelanggan ini belum punya akun piutang.");
            if (d.HargaJual != book || d.KodeAkunSelisih != "") await RequireAccount(d.KodeAkunSelisih, "Akun Pendapatan/Biaya");
            var special = new[] { "KodeAkunBG", "KodeAkunOverpayPelanggan", "KodeAkunDPPelanggan" }.Select(c => Text(company[c])).ToList();
            Require(!special.Contains(d.Via1) && !special.Contains(d.Via2), "Pembayaran dengan giro, DP, atau overpay belum didukung.");
            if (d.Via1 != "") await RequireAccount(d.Via1, "Rekening bayar", cash: true);
            if (d.Via2 != "") await RequireAccount(d.Via2, "Rekening bayar", cash: true);
        }
        else
        {
            await RequireAccount(d.KodeAkunBiaya, "Akun Biaya");
        }

        object? Optional(string value) => value == "" ? null : value;
        await work.Run("""
            UPDATE tbaset SET K_Status=@status, K_KodeAkunBiaya=@biaya, K_NoRef=@noref, K_TglRef=@tgl, K_KodePelanggan=@pelanggan,
              K_KodeMU=@mu, K_KursMU=1, K_KursInfo='', K_HargaJual=@harga, K_NilaiBuku=@buku, K_KodeAkunSelisih=@selisih,
              K_KodeAkunVia1=@via1, K_KodeAkunVia2=@via2, K_KodeAkunSaldo=NULL, K_JumlahVia1=@jumlah1, K_JumlahVia2=@jumlah2,
              K_JumlahSaldo=0, K_JumlahOverpay=0, K_bLunas=@lunas
            WHERE Kode=@noForm
            """,
            new()
            {
                ["noForm"] = d.Kode, ["status"] = d.Status, ["biaya"] = Optional(d.KodeAkunBiaya), ["noref"] = d.NoRef, ["tgl"] = d.TglPelepasan,
                ["pelanggan"] = Optional(d.KodePelanggan), ["mu"] = company["KodeMU"], ["harga"] = d.HargaJual, ["buku"] = book,
                ["selisih"] = Optional(d.KodeAkunSelisih), ["via1"] = Optional(d.Via1), ["via2"] = Optional(d.Via2),
                ["jumlah1"] = d.Jumlah1, ["jumlah2"] = d.Jumlah2, ["lunas"] = !sold || owed <= 0 ? "1" : "0",
            });
        await work.Run("DELETE FROM tbbayaredc WHERE TipeForm='KA' AND NoForm=@noForm");

        // Jadwal dulu, baru jurnal: jurnal memakai penyusutan yang tersisa.
        await ScheduleAsync(work, company, d.Kode, Terms(asset, bought, d.TglPelepasan), Text(asset["KodeAkunBiaya"]), Text(asset["KodeAkunAkumulasi"]));
        var depreciated = Number((await work.Row("SELECT IFNULL(SUM(JumlahSusut),0) N FROM tbasetsusut WHERE KodeAset=@noForm AND bSusutAwal='0'"))!["N"]);

        // Urutan dan penomoran baris mengikuti clsKSP "KA"; baris bernilai nol tidak disimpan.
        var lines = new List<(int No, string Akun, decimal Amount)>();
        var no = 0;
        void Add(string account, decimal amount)
        {
            no++;
            if (amount != 0) lines.Add((no, account, amount));
        }

        if (owed > 0) Add(receivable, owed);
        if (d.Jumlah1 != 0) Add(d.Via1, d.Jumlah1);
        if (d.Jumlah2 != 0) Add(d.Via2, d.Jumlah2);
        if (!sold) Add(d.KodeAkunBiaya, book);
        Add(Text(company["KodeAkunHistoricalBalance"]), cost - book - depreciated);
        Add(Text(asset["KodeAkunAkumulasi"]), depreciated);
        Add(Text(asset["KodeAkunAset"]), -cost);
        if (sold) Add(d.KodeAkunSelisih, -(d.HargaJual - book));
        await JournalAsync(work, $"KA/{d.Kode}", d.TglPelepasan, lines);

        await LogAsync(work, userId, workstation, "BARU", d.TglPelepasan, d.Kode, DisposalLog);
        await work.CommitAsync();
    }

    public async Task DeleteDisposalAsync(string kode, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, kode, cancellationToken);
        var company = await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        var asset = await work.Row("SELECT a.*, DATE_FORMAT(a.T_TglRef,'%Y-%m-%d') Tgl, DATE_FORMAT(a.K_TglRef,'%Y-%m-%d') Lepas FROM tbaset a WHERE a.Kode=@noForm FOR UPDATE")
            ?? throw new PurchaseRejectedException("Aset tidak ditemukan.");
        Require(Text(asset["K_Status"]) != "", "Aset ini belum dilepas.");
        var locked = await DisposalLockedAsync(work, asset);
        Require(locked == "", locked);
        var date = DateTime.ParseExact(Text(asset["Lepas"]), "yyyy-MM-dd", CultureInfo.InvariantCulture);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);

        await work.Run("UPDATE tbbg SET KursIN=1, TipeFormIN='', NoFormIN='', Dari='' WHERE TipeFormIN='KA' AND NoFormIN=@noForm");
        foreach (var table in new[] { "tblunasjual", "tbfakturjual", "tbservispelanggan" })
        {
            await work.Run($"UPDATE {table} SET TipeFormUseOverpay='', NoFormUseOverpay='' WHERE TipeFormUseOverpay='KA' AND NoFormUseOverpay=@noForm");
        }

        await work.Run("UPDATE tbaset SET K_TipeFormUseOverpay='', K_NoFormUseOverpay='' WHERE K_TipeFormUseOverpay='KA' AND K_NoFormUseOverpay=@noForm");
        await work.Run("UPDATE tbdp SET TipeFormUseDP='', NoFormUseDP='' WHERE TipeFormUseDP='KA' AND NoFormUseDP=@noForm");
        await work.Run("DELETE FROM tbju WHERE NoForm=CONCAT('KA/',@noForm)");
        await work.Run("DELETE FROM tbbayaredc WHERE NoForm=@noForm AND TipeForm='KA'");
        await work.Run("""
            UPDATE tbaset SET K_Status='', K_NoRef='', K_TglRef='9999-12-31', K_KodePelanggan=NULL, K_KodeMU=NULL, K_KursMU=1, K_KursInfo='',
              K_HargaJual=0, K_NilaiBuku=0, K_KodeAkunSelisih=NULL, K_KodeAkunBiaya=NULL, K_bLunas='0', K_KodeAkunVia1=NULL, K_KodeAkunVia2=NULL,
              K_KodeAkunSaldo=NULL, K_JumlahVia1=0, K_JumlahVia2=0, K_JumlahSaldo=0, K_JumlahOverpay=0, K_TipeFormUseOverpay='', K_NoFormUseOverpay='', K_bCetak='0'
            WHERE Kode=@noForm
            """);
        var bought = DateTime.ParseExact(Text(asset["Tgl"]), "yyyy-MM-dd", CultureInfo.InvariantCulture);
        await ScheduleAsync(work, company, kode, Terms(asset, bought, null), Text(asset["KodeAkunBiaya"]), Text(asset["KodeAkunAkumulasi"]));
        await LogAsync(work, userId, workstation, "HAPUS", date, Text(asset["Kode"]), DisposalLog);
        await work.CommitAsync();
    }

    private static AssetTerms Terms(Dictionary<string, object> a, DateTime bought, DateTime? released) => new(
        Text(a["MetodeSusut"]), bought, Number(a["T_NilaiAset"]), (int)Number(a["MasaPakai"]), Number(a["PersentaseSusut"]), Number(a["NilaiResidu"]),
        Text(a["PostingSusut"]), Whole(a["SusutPerTgl"]), Whole(a["SusutPerBln"]), Text(a["SusutMulai"]) == "1", released);

    private static int Whole(object value) => int.TryParse(Text(value), out var number) ? number : 0;

    private static async Task<decimal> BookValueAsync(Work work, decimal cost, DateTime date) =>
        cost - Number((await work.Row("SELECT IFNULL(SUM(JumlahSusut),0) N FROM tbasetsusut WHERE KodeAset=@noForm AND TglSusut<=@tgl",
            new() { ["noForm"] = work.Parameters["noForm"], ["tgl"] = date }))!["N"]);

    private static async Task<string> DisposalLockedAsync(Work work, Dictionary<string, object> row)
    {
        if (Text(row["K_NoFormUseOverpay"]) != "") return $"Tidak dapat hapus: sudah digunakan {Text(row["K_NoFormUseOverpay"])}.";
        var paid = await work.Row("SELECT NoForm FROM tblunasjual_item WHERE TipeForm='KA' AND KodeAset=@noForm LIMIT 1");
        return paid is null ? "" : $"Tidak dapat hapus: sudah digunakan {Text(paid["NoForm"])}.";
    }
}
