using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace TokoProBlaze.Infrastructure;

/// <param name="Tipe">FJ (faktur jual), CN (credit note), RJ (retur jual), atau TG (rekap faktur yang dititipkan).</param>
/// <param name="NoForm">Untuk TG berisi "nomor daftar asal#kode pelanggan".</param>
public sealed record CollectionRef(string Tipe, string NoForm);

public sealed record CollectionDraft(
    string NoForm, DateTime TglForm, string KodeKolektor, string Catatan,
    string? KodeSalesman, string? KodeTipePelanggan, string? KodeAreaPelanggan, string? KodeRutePelanggan,
    bool HanyaJatuhTempo, List<CollectionRef> Items);

/// <summary>Satu dokumen yang bisa atau sudah ditagih. Piutang bernilai negatif untuk CN dan retur.</summary>
public sealed record CollectionInvoice(
    string Tipe, string NoForm, DateTime TglForm, DateTime? JatuhTempo, string KodePelanggan, string NamaPelanggan,
    string Alamat, string KodeSalesman, string KodeTipePelanggan, string KodeAreaPelanggan, string KodeRutePelanggan,
    decimal TotalNet, decimal DiskonSB, decimal Piutang, int Titip = 0);

/// <param name="Status">U = menunggu, T = kembali.</param>
public sealed record StoredCollection(CollectionDraft Draft, string Status, string Versi, List<CollectionInvoice> Invoices);
public sealed record CollectionRow(string NoForm, DateTime TglForm, string Kolektor, int JumlahNota, decimal Total, string Status, string Catatan);
public sealed record CollectionOption(string Kode, string Nama);
public sealed record CollectionOptions(
    List<CollectionOption> Kolektor, List<CollectionOption> Salesman, List<CollectionOption> TipePelanggan,
    List<CollectionOption> AreaPelanggan, List<CollectionOption> RutePelanggan);

/// <summary>
/// Daftar Penagihan (TG) dan penanda Bukti Penitipan Faktur. Tidak membuat jurnal dan tidak mengubah faktur.
/// Tagihan servis/aset/giro, cabang, dan mata uang asing belum didukung.
/// </summary>
public sealed class LegacyMySqlCollectionWriter(string connectionString)
{
    private const string ChangedByOther = "Transaksi sudah diubah atau dihapus user lain. Buka ulang.";
    private const string LogType = "Daftar Penagihan";
    private const string NextVersion = "INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('TG', @noForm, 1) ON DUPLICATE KEY UPDATE Versi=ABS(Versi)+1";
    private static readonly StringComparer ByName = StringComparer.Create(CultureInfo.GetCultureInfo("id-ID"), ignoreCase: true);

    public async Task<string> NextNumberAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var prefix = "TG/" + date.ToString("yy/MM/", CultureInfo.InvariantCulture);
        await using var work = await Work.OpenAsync(connectionString, prefix, cancellationToken);
        var row = await work.Row("SELECT IFNULL(MAX(CAST(SUBSTRING(NoForm, 10) AS UNSIGNED)), 0) N FROM tbtagihjual WHERE NoForm LIKE CONCAT(@noForm,'%')");
        return prefix + (Number(row!["N"]) + 1).ToString("000000", CultureInfo.InvariantCulture);
    }

    public async Task<List<CollectionRow>> ListAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = await work.Rows("""
            SELECT h.NoForm, h.TglForm, IFNULL(k.Nama,'') Kolektor, IFNULL(h.JumlahNota,0) Nota,
              (SELECT IFNULL(SUM(i.JumlahPiutang),0) FROM tbtagihjual_item i WHERE i.NoForm=h.NoForm) Total,
              IFNULL(h.Status,'U') Status, IFNULL(h.Catatan,'') Catatan
            FROM tbtagihjual h LEFT JOIN tbkolektor k ON k.Kode=h.KodeKolektor
            WHERE h.TglForm BETWEEN @from AND @to ORDER BY h.TglForm DESC, h.NoForm DESC LIMIT 5000
            """, new() { ["from"] = from.Date, ["to"] = to.Date });
        return rows.Select(r => new CollectionRow(Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Kolektor"]),
            (int)Number(r["Nota"]), Number(r["Total"]), Text(r["Status"]), Text(r["Catatan"]))).ToList();
    }

    public async Task<CollectionOptions> OptionsAsync(CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        async Task<List<CollectionOption>> Read(string table, string where = "") =>
            (await work.Rows($"SELECT Kode, IFNULL(Nama,Kode) Nama FROM {table} {where} ORDER BY Kode"))
            .Select(r => new CollectionOption(Text(r["Kode"]), Text(r["Nama"]))).ToList();
        const string active = "WHERE IFNULL(bNonAktif,'0')='0'";
        return new CollectionOptions(
            await Read("tbkolektor", active), await Read("tbsalesman", active), await Read("tbtipepelanggan"),
            await Read("tbareapelanggan"), await Read("tbrutepelanggan"));
    }

    /// <summary>Faktur, CN, dan retur yang belum lunas dan tidak sedang dibawa daftar penagihan lain.</summary>
    public async Task<List<CollectionInvoice>> CandidatesAsync(DateTime date, string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        return await CandidatesAsync(work, await ReadCompanyAsync(work), date.Date);
    }

    public async Task<StoredCollection> LoadAsync(string noForm, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var header = await ReadEditableAsync(work);
        var invoices = await StoredItemsAsync(work);
        var draft = new CollectionDraft(
            noForm, Date(header["TglForm"]), Text(header["KodeKolektor"]), Text(header["Catatan"]),
            Optional(header["KodeSalesman"]), Optional(header["KodeTipePelanggan"]), Optional(header["KodeAreaPelanggan"]),
            Optional(header["KodeRutePelanggan"]), Flag(header["bHanyaJatuhTempo"]),
            invoices.Select(i => new CollectionRef(i.Tipe, i.NoForm)).ToList());
        return new StoredCollection(draft, Text(header["Status"]), await VersionAsync(work), invoices);
    }

    public Task SaveAsync(CollectionDraft draft, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, null, cancellationToken);

    public Task UpdateAsync(CollectionDraft draft, string versi, string userId, string workstation, CancellationToken cancellationToken = default) =>
        WriteAsync(draft, userId, workstation, versi, cancellationToken);

    /// <summary>Menandai daftar sudah dikembalikan kolektor; faktur yang belum lunas bisa ditagih lagi.</summary>
    public async Task MarkReturnedAsync(string noForm, string versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var header = await ReadHeaderAsync(work);
        Require(await VersionAsync(work) == versi, ChangedByOther);
        Require(Text(header["Status"]) != "T", "Daftar ini sudah berstatus Kembali.");
        await work.Run("UPDATE tbtagihjual SET Status='T' WHERE NoForm=@noForm");
        await work.Run(NextVersion);
        await LogAsync(work, userId, workstation, "STATUS", Date(header["TglForm"]), "Kembali", "");
        await work.CommitAsync();
    }

    /// <summary>Menandai faktur pelanggan terpilih sudah dititipkan; TokoPro melakukannya saat bukti dicetak ke printer.</summary>
    public Task MarkDepositedAsync(string noForm, string versi, List<string> customers, string userId, string workstation, CancellationToken cancellationToken = default) =>
        DepositAsync(noForm, versi, customers, true, userId, workstation, cancellationToken);

    public Task CancelDepositAsync(string noForm, string versi, List<string> customers, string userId, string workstation, CancellationToken cancellationToken = default) =>
        DepositAsync(noForm, versi, customers, false, userId, workstation, cancellationToken);

    private async Task DepositAsync(string noForm, string versi, List<string> customers, bool mark, string userId, string workstation, CancellationToken cancellationToken)
    {
        Require(customers.Count > 0, "Belum memilih pelanggan.");
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        await ReadEditableAsync(work);
        Require(await VersionAsync(work) == versi, ChangedByOther);
        var items = await StoredItemsAsync(work);
        var chosen = items.Where(i => customers.Contains(i.KodePelanggan)).ToList();
        Require(chosen.Count > 0, "Pelanggan itu tidak ada di daftar ini.");
        if (!mark)
        {
            Require(chosen.Any(i => i.Titip > 0), "Belum pernah ditandai dititipkan.");
            var used = await work.Row("SELECT NoForm FROM tbtagihjual_item WHERE NoTagih=@noForm LIMIT 1");
            Require(used is null, $"Tidak bisa dibatalkan, sudah dipakai di daftar {(used is null ? "" : Text(used["NoForm"]))}.");
        }

        foreach (var customer in chosen.Select(i => i.KodePelanggan).Distinct())
        {
            var set = mark ? "IFNULL(NULLIF(bCetakBuktiPenitipanFaktur,''),'0')+1" : "'0'";
            await work.Run($"""
                UPDATE tbtagihjual_item i
                  LEFT JOIN tbfakturjual f ON f.NoForm=i.NoFaktur
                  LEFT JOIN tbreturjual r ON r.NoForm=i.NoRetur
                SET i.bCetakBuktiPenitipanFaktur={set}
                WHERE i.NoForm=@noForm AND COALESCE(f.KodePelanggan, r.KodePelanggan, i.TGRekap_KodePelanggan)=@pelanggan
                """, new() { ["noForm"] = noForm, ["pelanggan"] = customer });
        }

        var names = string.Join(", ", chosen.OrderBy(i => i.KodePelanggan, StringComparer.OrdinalIgnoreCase).Select(i => i.NamaPelanggan).Distinct());
        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Bukti Penitipan Faktur', @noForm, @tipe, CURDATE(), CURTIME(), @awal, '')
            """,
            new()
            {
                ["user"] = userId, ["komputer"] = workstation, ["noForm"] = noForm,
                ["tipe"] = mark ? "CETAK" : "CETAK [BATAL]", ["awal"] = mark ? $"[HALF]: {names}" : names,
            });
        await work.CommitAsync();
    }

    public async Task DeleteAsync(string noForm, string versi, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, noForm, cancellationToken);
        var header = await ReadEditableAsync(work);
        Require(await VersionAsync(work) == versi, ChangedByOther);
        Require(!await DepositedAsync(work), "Tidak dapat dihapus, sudah ada bukti penitipan faktur.");
        var date = Date(header["TglForm"]);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, await ReadCompanyAsync(work), date);

        var log = Summary(header);
        await work.Run("DELETE FROM tbtagihjual_item WHERE NoForm=@noForm");
        await work.Run("DELETE FROM tbtagihjual WHERE NoForm=@noForm");
        // Versi negatif menandai transaksi yang sudah dihapus.
        await work.Run("INSERT INTO tbversiform (TipeForm, NoForm, Versi) VALUES ('TG', @noForm, -1) ON DUPLICATE KEY UPDATE Versi=-(ABS(Versi)+1)");
        await LogAsync(work, userId, workstation, "HAPUS", date, log, "");
        await work.CommitAsync();
    }

    private async Task WriteAsync(CollectionDraft draft, string userId, string workstation, string? versi, CancellationToken cancellationToken)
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

    private static async Task RunAsync(Work work, CollectionDraft draft, string userId, string workstation, string? versi)
    {
        var edit = versi is not null;
        var date = draft.TglForm.Date;
        Require(draft.NoForm.Length > 0, "No Form belum diisi.");
        Require(draft.Items.Count > 0, "Belum ada faktur yg ditagih.");
        Require(draft.Items.Distinct().Count() == draft.Items.Count, "Ada faktur yang dipilih dua kali.");

        var company = await ReadCompanyAsync(work);
        await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, date);

        var beforeLog = "";
        var oldCollector = "";
        var status = "U";
        var stored = new List<CollectionInvoice>();
        var locked = false;
        if (edit)
        {
            var header = await ReadEditableAsync(work);
            Require(await VersionAsync(work) == versi, ChangedByOther);
            await LegacyMySqlSalesWriter.RequireOpenPeriodAsync(work, company, Date(header["TglForm"]));
            beforeLog = $"{draft.NoForm} [{Day(Date(header["TglForm"]))}]|{Summary(header)}";
            oldCollector = Text(header["KodeKolektor"]);
            status = Text(header["Status"]);
            stored = await StoredItemsAsync(work);
            locked = await DepositedAsync(work);
            Require(!locked || draft.Items.ToHashSet().SetEquals(stored.Select(s => new CollectionRef(s.Tipe, s.NoForm))),
                "Sudah ada bukti penitipan faktur, fakturnya tidak bisa diubah.");
        }
        else
        {
            Require(await work.Row("SELECT NoForm FROM tbtagihjual WHERE NoForm=@noForm") is null, $"No Form '{draft.NoForm}' sudah digunakan.");
        }

        if (Flag(company["bPakaiKolektor"]))
        {
            Require(draft.KodeKolektor.Length > 0, "Kolektor belum diisi.");
        }
        if (draft.KodeKolektor.Length > 0)
        {
            var collector = await work.Row("SELECT IFNULL(bNonAktif,'0') N FROM tbkolektor WHERE Kode=@kode", new() { ["kode"] = draft.KodeKolektor });
            Require(collector is not null && (!Flag(collector["N"]) || draft.KodeKolektor == oldCollector), "Kolektor tidak valid.");
        }

        // Baris lama mempertahankan nilai piutang saat pertama ditagihkan, seperti di TokoPro.
        var available = (await CandidatesAsync(work, company, date)).ToDictionary(c => new CollectionRef(c.Tipe, c.NoForm));
        foreach (var item in stored) available[new CollectionRef(item.Tipe, item.NoForm)] = item;
        var lines = draft.Items.Select(i => available.TryGetValue(i, out var found)
            ? found
            : throw new PurchaseRejectedException($"'{i.NoForm}' tidak bisa ditagih (sudah lunas, tanggalnya setelah daftar ini, atau sedang dibawa daftar lain)."))
            // TokoPro menyimpan sesuai tampilannya: dikelompokkan per nama pelanggan, urutan masuk dipertahankan.
            .OrderBy(l => l.NamaPelanggan, ByName).ToList();
        var total = lines.Sum(l => l.Piutang);

        if (!edit)
        {
            await work.Run("INSERT INTO tbtagihjual (NoForm, TglForm, bCetak) VALUES (@noForm, @tgl, '0')",
                new() { ["noForm"] = draft.NoForm, ["tgl"] = date });
        }

        var currencies = await work.Rows("SELECT Kode FROM tbmu ORDER BY Kode");
        var info = "TOTAL PENAGIHAN:\r\n" + string.Concat(currencies.Select(m =>
            $"     {Text(m["Kode"])} {(Text(m["Kode"]) == Text(company["KodeMU"]) ? total : 0).ToString("#,##0", CultureInfo.GetCultureInfo("id-ID"))}"));

        await work.Run("""
            UPDATE tbtagihjual SET TglForm=@tgl, NoPrefix='', KursInfo='', KodeKolektor=@kolektor, KodeTipePelanggan=@tipe,
              KodeAreaPelanggan=@area, KodeRutePelanggan=@rute, KodeSalesman=@sales, KodeMU=NULL, bHanyaJatuhTempo=@jt,
              TotalInfo=@info, JumlahNota=@nota, Catatan=@catatan, Status=@status
            WHERE NoForm=@noForm
            """,
            new()
            {
                ["noForm"] = draft.NoForm, ["tgl"] = date, ["kolektor"] = Optional(draft.KodeKolektor),
                ["tipe"] = Optional(draft.KodeTipePelanggan), ["area"] = Optional(draft.KodeAreaPelanggan),
                ["rute"] = Optional(draft.KodeRutePelanggan), ["sales"] = Optional(draft.KodeSalesman),
                ["jt"] = draft.HanyaJatuhTempo ? "1" : "0", ["info"] = info.Trim(), ["nota"] = lines.Count,
                ["catatan"] = draft.Catatan, ["status"] = status,
            });

        if (!locked) await work.Run("DELETE FROM tbtagihjual_item WHERE NoForm=@noForm");
        for (var i = 0; !locked && i < lines.Count; i++)
        {
            var line = lines[i];
            var recap = line.Tipe == "TG";
            await work.Run("""
                INSERT INTO tbtagihjual_item (NoForm, NoItem, TipeForm, NoFaktur, NoRetur, NoTagih, DiskonSB, JumlahPiutang,
                  bCetakBuktiPenitipanFaktur, TGRekap_KodePelanggan, TGRekap_TotalNET)
                VALUES (@noForm, @no, @tipe, @faktur, @retur, @tagih, @diskon, @piutang, @titip, @pelanggan, @net)
                """,
                new()
                {
                    ["noForm"] = draft.NoForm, ["no"] = i + 1, ["tipe"] = line.Tipe,
                    ["faktur"] = line.Tipe is "FJ" or "CN" ? line.NoForm : null, ["retur"] = line.Tipe == "RJ" ? line.NoForm : null,
                    ["tagih"] = recap ? line.NoForm.Split('#')[0] : null, ["diskon"] = line.DiskonSB, ["piutang"] = line.Piutang,
                    ["titip"] = recap ? "" : "0", ["pelanggan"] = recap ? line.KodePelanggan : null, ["net"] = recap ? line.TotalNet : 0,
                });
        }

        await work.Run(NextVersion);

        var summary = Summary((await work.Row("SELECT * FROM tbtagihjual WHERE NoForm=@noForm"))!);
        if (edit) await LogAsync(work, userId, workstation, "UBAH", date, beforeLog, $"{draft.NoForm} [{Day(date)}]|{summary}");
        else await LogAsync(work, userId, workstation, "BARU", date, summary, "");
    }

    private static async Task<List<CollectionInvoice>> CandidatesAsync(Work work, Dictionary<string, object> company, DateTime date)
    {
        // Sedang dibawa daftar lain (status menunggu), atau fakturnya dititipkan bila preferensi rekap titip aktif.
        var titip = Text(company["SettingLain"]).Contains("|bRekapFakturTitip|") ? "OR i.bCetakBuktiPenitipanFaktur>='1'" : "";
        string Busy(string column) =>
            $"NOT EXISTS (SELECT 1 FROM tbtagihjual_item i JOIN tbtagihjual t ON t.NoForm=i.NoForm WHERE i.{column}=h.NoForm AND i.NoForm<>@noForm AND (t.Status='U' {titip}))";
        var delivered = Text(company["SettingLain"]).Contains("|bTGNonFL|") ? "AND h.StatusKirim='P'" : "";
        const string paid = "(SELECT IFNULL(SUM(l.JumlahBayar0+l.JumlahDiskon0),0) FROM tblunasjual_item l JOIN tblunasjual u ON u.NoForm=l.NoForm WHERE";
        const string customer = """
            h.KodePelanggan, IFNULL(p.Nama,'') Nama, IFNULL(h.AlamatTujuan,'') Alamat, IFNULL(h.KodeSalesman,'') Sales,
            IFNULL(p.KodeTipePelanggan,'') Tipe1, IFNULL(p.KodeAreaPelanggan,'') Area, IFNULL(p.KodeRutePelanggan,'') Rute
            """;
        const string discount = "IF(h.TglDiskonSB>=@tgl, IFNULL(h.DiskonSB,0), 0)";

        var rows = await work.Rows($"""
            SELECT * FROM (
              SELECT 'FJ' Tipe, h.NoForm, h.TglForm, h.JatuhTempo, {customer}, h.TotalNET Net, {discount} Diskon,
                (h.TotalNET-(IFNULL(h.JumlahVia1,0)+IFNULL(h.JumlahVia2,0))) - {paid} l.NoFaktur=h.NoForm AND l.TipeForm=h.TipeForm)
                - {discount} - IF(p.KodeTipePajak IN ('05','06'), h.TotalPajak, 0) Piutang
              FROM tbfakturjual h LEFT JOIN tbpelanggan p ON p.Kode=h.KodePelanggan
              WHERE h.TipeForm='FJ' AND h.TglForm<=@tgl AND h.bLunas='0' AND h.SubTotal<>0 {delivered} AND {Busy("NoFaktur")}
              HAVING Piutang<>0
              UNION ALL
              SELECT 'CN', h.NoForm, h.TglForm, NULL, {customer}, -h.TotalNET, 0,
                -(h.TotalNET-(IFNULL(h.JumlahVia1,0)+IFNULL(h.JumlahVia2,0))) - {paid} l.NoFaktur=h.NoForm AND l.TipeForm=h.TipeForm) Piutang
              FROM tbfakturjual h LEFT JOIN tbpelanggan p ON p.Kode=h.KodePelanggan
              WHERE h.TipeForm='CN' AND h.TglForm<=@tgl AND h.bLunas='0' AND h.SubTotal<>0 AND {Busy("NoFaktur")}
              HAVING Piutang<0
              UNION ALL
              SELECT 'RJ', h.NoForm, h.TglForm, NULL, {customer}, -h.TotalNET, 0,
                -(h.TotalNET-(IFNULL(h.JumlahVia1,0)+IFNULL(h.JumlahVia2,0))) - {paid} l.NoRetur=h.NoForm) Piutang
              FROM tbreturjual h LEFT JOIN tbpelanggan p ON p.Kode=h.KodePelanggan
              WHERE h.TglForm<=@tgl AND h.bLunas='0' AND h.SubTotal<>0 AND {Busy("NoRetur")}
                AND h.NoForm NOT IN (SELECT NoFormRJ FROM tbfjcn WHERE NoFormRJ IS NOT NULL)
              HAVING Piutang<0
            ) x ORDER BY Nama, Tipe, JatuhTempo, NoForm
            """,
            new() { ["noForm"] = work.Parameters["noForm"], ["tgl"] = date });
        var result = rows.Select(Invoice).ToList();
        if (titip != "") result.AddRange(await RecapAsync(work, date, paid));
        return result;
    }

    /// <summary>Faktur yang dititipkan ditagih lagi sebagai satu baris per pelanggan per daftar asal, seperti TokoPro.</summary>
    private static async Task<List<CollectionInvoice>> RecapAsync(Work work, DateTime date, string paid)
    {
        var rows = await work.Rows($"""
            SELECT 'TG' Tipe, CONCAT(x.Asal,'#',x.KodePelanggan) NoForm, a.TglForm, NULL JatuhTempo, x.KodePelanggan,
              IFNULL(p.Nama,'') Nama, '' Alamat, '' Sales, IFNULL(p.KodeTipePelanggan,'') Tipe1,
              IFNULL(p.KodeAreaPelanggan,'') Area, IFNULL(p.KodeRutePelanggan,'') Rute,
              SUM(x.Net) Net, 0 Diskon, SUM(x.Piutang) Piutang
            FROM (
              -- Faktur yang dititipkan lebih dari sekali ikut daftar yang terbaru.
              SELECT MAX(i.NoForm) Asal, h.NoForm, h.KodePelanggan, h.TotalNET Net,
                (h.TotalNET-(IFNULL(h.JumlahVia1,0)+IFNULL(h.JumlahVia2,0))) - {paid} l.NoFaktur=h.NoForm AND l.TipeForm=h.TipeForm) Piutang
              FROM tbtagihjual_item i JOIN tbfakturjual h ON h.NoForm=i.NoFaktur
              WHERE i.bCetakBuktiPenitipanFaktur>='1' AND h.bLunas='0' AND h.SubTotal<>0 AND h.TglForm<=@tgl AND h.TipeForm='FJ'
              GROUP BY h.NoForm
              UNION ALL
              SELECT MAX(i.NoForm), h.NoForm, h.KodePelanggan, -h.TotalNET,
                -(h.TotalNET-(IFNULL(h.JumlahVia1,0)+IFNULL(h.JumlahVia2,0))) - {paid} l.NoRetur=h.NoForm)
              FROM tbtagihjual_item i JOIN tbreturjual h ON h.NoForm=i.NoRetur
              WHERE i.bCetakBuktiPenitipanFaktur>='1' AND h.bLunas='0' AND h.SubTotal<>0 AND h.TglForm<=@tgl
              GROUP BY h.NoForm
            ) x
              JOIN tbtagihjual a ON a.NoForm=x.Asal
              LEFT JOIN tbpelanggan p ON p.Kode=x.KodePelanggan
            WHERE a.Status<>'U' AND a.NoForm<>@noForm
              AND NOT EXISTS (SELECT 1 FROM tbtagihjual_item r JOIN tbtagihjual t ON t.NoForm=r.NoForm
                WHERE r.NoTagih=x.Asal AND r.TGRekap_KodePelanggan=x.KodePelanggan AND t.Status='U' AND t.NoForm<>@noForm)
            GROUP BY x.KodePelanggan, x.Asal
            HAVING Piutang<>0
            ORDER BY Nama, NoForm
            """, new() { ["noForm"] = work.Parameters["noForm"], ["tgl"] = date });
        return rows.Select(Invoice).ToList();
    }

    private static async Task<List<CollectionInvoice>> StoredItemsAsync(Work work) =>
        (await work.Rows("""
            SELECT i.TipeForm Tipe,
              IF(i.TipeForm='TG', CONCAT(i.NoTagih,'#',i.TGRekap_KodePelanggan), IFNULL(i.NoFaktur, i.NoRetur)) NoForm,
              COALESCE(f.TglForm, r.TglForm, s.TglForm) TglForm,
              IF(i.TipeForm='FJ', f.JatuhTempo, NULL) JatuhTempo,
              COALESCE(f.KodePelanggan, r.KodePelanggan, i.TGRekap_KodePelanggan) KodePelanggan,
              IFNULL(p.Nama,'') Nama, IFNULL(IFNULL(f.AlamatTujuan, r.AlamatTujuan),'') Alamat,
              IFNULL(IFNULL(f.KodeSalesman, r.KodeSalesman),'') Sales, IFNULL(p.KodeTipePelanggan,'') Tipe1,
              IFNULL(p.KodeAreaPelanggan,'') Area, IFNULL(p.KodeRutePelanggan,'') Rute,
              IF(i.TipeForm='TG', i.TGRekap_TotalNET, IF(i.TipeForm='FJ', f.TotalNET, -IFNULL(f.TotalNET, r.TotalNET))) Net,
              i.DiskonSB Diskon, i.JumlahPiutang Piutang, IFNULL(NULLIF(i.bCetakBuktiPenitipanFaktur,''),'0') Titip
            FROM tbtagihjual_item i
              LEFT JOIN tbfakturjual f ON f.NoForm=i.NoFaktur
              LEFT JOIN tbreturjual r ON r.NoForm=i.NoRetur
              LEFT JOIN tbtagihjual s ON s.NoForm=i.NoTagih
              LEFT JOIN tbpelanggan p ON p.Kode=COALESCE(f.KodePelanggan, r.KodePelanggan, i.TGRekap_KodePelanggan)
            WHERE i.NoForm=@noForm ORDER BY i.NoItem
            """)).Select(Invoice).ToList();

    private static CollectionInvoice Invoice(Dictionary<string, object> r) => new(
        Text(r["Tipe"]), Text(r["NoForm"]), Date(r["TglForm"]), r["JatuhTempo"] is DBNull ? null : Date(r["JatuhTempo"]),
        Text(r["KodePelanggan"]), Text(r["Nama"]), Text(r["Alamat"]), Text(r["Sales"]), Text(r["Tipe1"]), Text(r["Area"]),
        Text(r["Rute"]), Number(r["Net"]), Number(r["Diskon"]), Number(r["Piutang"]),
        r.TryGetValue("Titip", out var titip) ? (int)Number(titip) : 0);

    private static async Task<Dictionary<string, object>> ReadHeaderAsync(Work work) =>
        await work.Row("SELECT * FROM tbtagihjual WHERE NoForm=@noForm FOR UPDATE")
        ?? throw new PurchaseRejectedException("Transaksi tidak ditemukan.");

    private static async Task<Dictionary<string, object>> ReadEditableAsync(Work work)
    {
        var header = await ReadHeaderAsync(work);
        Require(Text(header["NoPrefix"]) == "" && await work.Row("""
                SELECT NoItem FROM tbtagihjual_item WHERE NoForm=@noForm
                  AND TipeForm NOT IN ('FJ','CN','RJ','TG') LIMIT 1
                """) is null,
            "Daftar ini memakai fitur yang belum didukung (servis, aset, atau giro); ubah atau hapus lewat TokoPro lama.");
        return header;
    }

    private static async Task<bool> DepositedAsync(Work work) =>
        await work.Row("SELECT NoItem FROM tbtagihjual_item WHERE NoForm=@noForm AND bCetakBuktiPenitipanFaktur>='1' LIMIT 1") is not null;

    /// <summary>Dihitung dari isi daftar: TG lama belum punya baris di tbversiform.</summary>
    private static async Task<string> VersionAsync(Work work)
    {
        var rows = await work.Rows("SELECT * FROM tbtagihjual WHERE NoForm=@noForm");
        rows.AddRange(await work.Rows("SELECT * FROM tbtagihjual_item WHERE NoForm=@noForm ORDER BY NoItem"));
        var content = string.Join('\n', rows.Select(r => string.Join('|', r.Where(c => c.Key != "bCetak").Select(c => Text(c.Value)))));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
    }

    private static async Task<Dictionary<string, object>> ReadCompanyAsync(Work work) =>
        await work.Row("SELECT * FROM tbumum LIMIT 1") ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");

    /// <summary>"Kolektor|total|jumlah nota" seperti yang dicatat TokoPro.</summary>
    private static string Summary(Dictionary<string, object> header) =>
        $"{Text(header["KodeKolektor"])}|{Text(header["TotalInfo"]).Replace("\r\n", " ")}|{(int)Number(header["JumlahNota"])}";

    private static Task LogAsync(Work work, string userId, string workstation, string type, DateTime date, string before, string after) =>
        work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, @form, CONCAT(@noForm,' [',DATE_FORMAT(@tanggal,'%Y-%m-%d'),']'), @tipe, CURDATE(), CURTIME(), @awal, @akhir)
            """,
            new() { ["user"] = userId, ["komputer"] = workstation, ["form"] = LogType, ["noForm"] = work.Parameters["noForm"], ["tanggal"] = date, ["tipe"] = type, ["awal"] = before, ["akhir"] = after });

    private static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    private static string? Optional(object? value) => value is null or DBNull || Text(value) == "" ? null : Text(value);
    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;
    private static bool Flag(object value) => Text(value) is "1" or "True";

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}
