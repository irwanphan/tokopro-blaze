using System.Globalization;
using System.Xml.Linq;

namespace TokoProBlaze.Infrastructure;

/// <param name="Dpp">DPP rupiah yang tersimpan, atau dari faktur bila belum disimpan.</param>
/// <param name="Selisih">Nilai tersimpan tidak sama lagi dengan nilai faktur.</param>
public sealed record TaxInvoiceRow(string TipeForm, string NoForm, DateTime TglForm, string Pelanggan, string NamaPajak, string Npwp, string Nik,
    string NoFakturPajak, decimal Dpp, decimal Ppn, bool Tersimpan, bool Selisih, int Ekspor, string NotaPemasok);
public sealed record TaxInvoiceItem(string TipeForm, string NoForm, string NoFakturPajak);
/// <param name="Input">Pajak masukan (pembelian); selain itu pajak keluaran.</param>
public sealed record TaxInvoiceSave(int Year, int Month, bool Recalculate, List<TaxInvoiceItem> Items, bool Input = false);
/// <param name="NoForms">Null = semua faktur pada rentang tanggal.</param>
public sealed record TaxExportRequest(DateTime From, DateTime To, List<string>? NoForms, bool Reference, bool LongName, bool Uppercase, bool SkipNumbered);
public sealed record TaxExportFile(string FileName, string Xml, int Count);

/// <summary>
/// Faktur Pajak seperti frmFakturPajak dan ekspor Coretax frmExportFakturPajak TokoPro.
/// Belum didukung: servis, debit/credit note, aset, ekspor retur, gunggungan, dan kurs selain 1 pada ekspor.
/// </summary>
public sealed class LegacyMySqlTaxInvoiceWriter(string connectionString)
{
    public async Task<List<TaxInvoiceRow>> ListAsync(int year, int month, bool input = false, CancellationToken cancellationToken = default)
    {
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        return (await ReadAsync(work, year, month, input)).Select(Row).ToList();
    }

    public async Task<int> SaveAsync(TaxInvoiceSave save, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        Require(save.Items.Count > 0, "Belum ada faktur yang dicentang.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var rows = (await ReadAsync(work, save.Year, save.Month, save.Input)).ToDictionary(r => (Text(r["TipeForm"]), Text(r["NoForm"])));
        var company = await work.Row("SELECT NamaPajak FROM tbumum LIMIT 1")
            ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");

        foreach (var item in save.Items)
        {
            Require(rows.TryGetValue((item.TipeForm, item.NoForm), out var row), $"{item.NoForm} tidak ada di daftar bulan ini. Tampilkan ulang.");
            var number = item.NoFakturPajak.Trim();
            var saved = Text(row!["Tersimpan"]) == "1";
            var previous = Text(row["NoFakturPajak"]);
            Require(number.Length <= 100, $"Nomor faktur pajak {item.NoForm} terlalu panjang.");
            // Nomor yang baru diketik harus masuk rentang Referensi Nomor Faktur, seperti di desktop.
            if (!save.Input && item.TipeForm == "FJ" && number.Length > 0 && previous.Trim().Length == 0)
            {
                Require(await work.Row("SELECT Awal FROM tbrefnofakpjk WHERE Awal<@nomor AND Akhir>@nomor LIMIT 1", new() { ["nomor"] = number }) is not null,
                    $"No Faktur Pajak {number} ({item.NoForm}) tidak ditemukan dalam Range Referensi Nomor Faktur.");
            }

            var fresh = !saved || save.Recalculate;
            var values = new Dictionary<string, object?>
            {
                ["noForm"] = item.NoForm, ["tipe"] = item.TipeForm, ["tgl"] = Date(row["TglForm"]), ["nomor"] = number,
                ["mu"] = Text(row["KodeMU"]), ["kurs"] = Number(row["KursPajak"]),
                ["dpp"] = fresh ? Number(row["FakturDPP"]) : Number(row["DPPRp"]),
                ["ppn"] = fresh ? Number(row["FakturPPN"]) : Number(row["PPNRp"]),
                ["nama"] = Text(company["NamaPajak"]), ["teretur"] = Text(row["NoTeretur"]), ["tglTeretur"] = Date(row["TglTeretur"]),
                ["bebas"] = Text(row["bPPNDibebaskan"]), ["ket"] = Text(row["KetTambahan"]),
            };
            if (save.Input)
            {
                await SaveInputAsync(work, values, item.TipeForm);
                continue;
            }

            await work.Run("""
                INSERT INTO tbfakturpajak (NoForm, TglForm, TipeForm, Kelompok, NoFakturPajak, KodeMU, KursPajak, DPPRp, PPNRp, AtasNama, LabelJumlah,
                  bAdjust, bCetak, NoTeretur, TglTeretur, bPPNDibebaskan, KetTambahan)
                VALUES (@noForm, @tgl, @tipe, 'K', @nomor, @mu, @kurs, @dpp, @ppn, @nama, 'HARGA JUAL', '0', '0', @teretur, @tglTeretur, @bebas, @ket)
                ON DUPLICATE KEY UPDATE TglForm=@tgl, NoFakturPajak=@nomor, DPPRp=@dpp, PPNRp=@ppn
                """, values);
        }

        var after = await ReadAsync(work, save.Year, save.Month, input: false);
        var id = CultureInfo.GetCultureInfo("id-ID");
        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Faktur Pajak', @periode, 'FAKTUR PAJAK', CURDATE(), CURTIME(), @awal, '')
            """,
            new()
            {
                ["user"] = userId, ["komputer"] = workstation,
                ["periode"] = new DateTime(save.Year, save.Month, 1).ToString("MMMM yyyy", id),
                ["awal"] = $"DPP:{after.Sum(r => Number(r["DPPRp"])).ToString("#,##0", id)} PPN:{after.Sum(r => Number(r["PPNRp"])).ToString("#,##0", id)}",
            });
        await work.CommitAsync();
        return save.Items.Count;
    }

    private static async Task SaveInputAsync(Work work, Dictionary<string, object?> values, string type)
    {
        await work.Run("""
            INSERT INTO tbfakturpajak (NoForm, TglForm, TipeForm, Kelompok, NoFakturPajak, KodeMU, KursPajak, DPPRp, PPNRp, AtasNama, LabelJumlah,
              bAdjust, bCetak, NoTeretur, TglTeretur)
            VALUES (@noForm, @tgl, @tipe, 'M', @nomor, @mu, @kurs, @dpp, @ppn, '', '', '0', '0', @teretur, @tglTeretur)
            ON DUPLICATE KEY UPDATE NoFakturPajak=@nomor, KodeMU=@mu, KursPajak=@kurs, DPPRp=@dpp, PPNRp=@ppn, AtasNama='', LabelJumlah='',
              NoTeretur=@teretur, TglTeretur=@tglTeretur
            """, values);
        // Nomor faktur pajak pemasok juga dicatat di faktur belinya.
        if (type == "FB") await work.Run("UPDATE tbfakturbeli SET NoFakturPajak=@nomor WHERE NoForm=@noForm", values);
    }

    public async Task<TaxExportFile> ExportAsync(TaxExportRequest request, string userId, string workstation, CancellationToken cancellationToken = default)
    {
        Require(request.From.Date <= request.To.Date, "Rentang tanggal terbalik.");
        Require(request.NoForms is null || request.NoForms.Count > 0, "Belum ada faktur yang dicentang.");
        await using var work = await Work.OpenAsync(connectionString, "", cancellationToken);
        var company = await work.Row("SELECT AkunCoretax, IDTKU, SettingLain FROM tbumum LIMIT 1")
            ?? throw new PurchaseRejectedException("Pengaturan perusahaan tidak ditemukan.");
        var tin = Tin(Text(company["AkunCoretax"]));
        Require(tin.Length > 0, "Akun Coretax perusahaan belum diisi.");

        var invoices = await work.Rows("""
            SELECT p.NoForm, f.TglForm, IFNULL(p.KursPajak,1) KursPajak, f.bInclusive, f.PersenPajak, IFNULL(j.FaktorNilaiLain,1) FaktorNilaiLain,
              c.NamaPajak, c.NPWP, c.NIK, c.bNonNPWP, c.AlamatPajak, c.KodeTipePajak, c.Email, c.IDTKU,
              IFNULL(d.bPPNDibebaskan,'0') bPPNDibebaskan, IFNULL(k.KodeAddInfoRef,'') KodeAddInfoRef, IFNULL(k.KodeFacilityRef,'') KodeFacilityRef
            FROM tbfakturpajak p
            JOIN tbfakturjual f ON f.NoForm=p.NoForm
            JOIN tbpelanggan c ON c.Kode=f.KodePelanggan
            LEFT JOIN tbpajak j ON j.Kode=f.KodePajak
            LEFT JOIN tbkettambahandetailppn k ON k.KodeRef=p.KetTambahan
            LEFT JOIN (SELECT i.NoForm, x.bPPNDibebaskan FROM tbfakturjual_item i JOIN tbfakturpajak q ON q.NoForm=i.NoForm AND q.TipeForm='FJ'
                JOIN tbbarang_detppn x ON x.KodeBarang=i.KodeBarang WHERE q.TglForm BETWEEN @from AND @to GROUP BY i.NoForm) d ON d.NoForm=f.NoForm
            WHERE p.TipeForm='FJ' AND p.Kelompok='K' AND p.TglForm BETWEEN @from AND @to AND TRIM(c.NamaPajak)<>''
              AND (@lewati='0' OR TRIM(IFNULL(p.NoFakturPajak,''))='')
            ORDER BY c.Kode, p.NoForm
            """, new() { ["from"] = request.From.Date, ["to"] = request.To.Date, ["lewati"] = request.SkipNumbered ? "1" : "0" });
        if (request.NoForms is not null)
        {
            var wanted = request.NoForms.ToHashSet();
            invoices = invoices.Where(r => wanted.Contains(Text(r["NoForm"]))).ToList();
        }

        Require(invoices.Count > 0, "Tidak ada faktur yang bisa diekspor. Faktur harus sudah disimpan di daftar dan pelanggannya punya Nama Pajak.");

        var bySmallUnit = Text(company["SettingLain"]).Contains("|HargaSatuanOrientasiSatuan1|", StringComparison.OrdinalIgnoreCase);
        var units = (await work.Rows("SELECT Kode, Tag FROM tbunit ORDER BY Kode")).Select(u => (Kode: Text(u["Kode"]), Tag: Text(u["Tag"]))).ToList();
        var list = new XElement("ListOfTaxInvoice");
        foreach (var invoice in invoices)
        {
            var noForm = Text(invoice["NoForm"]);
            Require(Number(invoice["KursPajak"]) == 1, $"{noForm} memakai kurs pajak selain 1; ekspor lewat TokoPro lama.");
            var goods = new XElement("ListOfGoodService");
            var trxCode = Text(invoice["bPPNDibebaskan"]) == "1" ? "08" : Text(invoice["KodeTipePajak"]);
            var items = await work.Rows("""
                SELECT i.NamaBarang, i.Qty, i.Satuan, i.HargaSatuan, i.DiskonRp, i.JumlahHarga, i.NETDiskonItem, i.NETDiskonFaktur,
                  IF(b.KodeTipeBarang='BRG' OR b.KodeTipeBarang='PKT','A','B') Opt, b.QtyBagi1, b.Satuan1, b.Satuan2, b.Satuan3, b.Satuan4, b.Qty2, b.Qty3, b.Qty4,
                  IFNULL(x.CodeBrgJasaRef,'000000') CodeBrgJasaRef
                FROM tbfakturjual f
                JOIN tbfakturjual_item i ON i.NoForm=f.NoForm
                LEFT JOIN tbbarang b ON b.Kode=i.KodeBarang
                LEFT JOIN tbbarang_detppn x ON x.KodeBarang=b.Kode
                WHERE f.NoForm=@noForm AND f.TipeForm='FJ' AND f.KodePajak IS NOT NULL AND i.KodePaket IS NULL AND i.bPajak='1'
                ORDER BY i.NoItem
                """, new() { ["noForm"] = noForm });
            var rate = Number(invoice["PersenPajak"]);
            var factor = Number(invoice["FaktorNilaiLain"]);
            foreach (var item in items)
            {
                goods.Add(GoodService(item, units, rate, factor, Text(invoice["bInclusive"]) == "1", bySmallUnit, request));
            }

            list.Add(TaxInvoice(invoice, trxCode, tin, tin + Text(company["IDTKU"]), request.Reference ? noForm : "", goods));
        }

        XNamespace xsi = "http://www.w3.org/2001/XMLSchema-instance";
        var root = new XElement("TaxInvoiceBulk",
            new XAttribute(XNamespace.Xmlns + "xsi", xsi),
            new XAttribute(xsi + "noNamespaceSchemaLocation", "TaxInvoice.xsd"),
            new XElement("TIN", tin),
            list);

        // Penghitung Export di daftar.
        if (request.NoForms is null)
        {
            await work.Run("""
                UPDATE tbfakturpajak SET bCetak=bCetak+1
                WHERE TipeForm='FJ' AND Kelompok='K' AND TglForm BETWEEN @from AND @to AND NoFakturPajak<>'-- digunggung --'
                """, new() { ["from"] = request.From.Date, ["to"] = request.To.Date });
        }
        else
        {
            foreach (var invoice in invoices)
            {
                await work.Run("UPDATE tbfakturpajak SET bCetak=bCetak+1 WHERE TipeForm='FJ' AND NoForm=@noForm",
                    new() { ["noForm"] = Text(invoice["NoForm"]) });
            }
        }

        var range = $"[{request.From.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)} sd {request.To.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)}]";
        await work.Run("""
            INSERT INTO tblog (IDUser, Workstation, TipeForm, NoForm, TipeLog, TglLog, WktLog, Awal, Akhir)
            VALUES (@user, @komputer, 'Export XML Coretax', '', 'EXPORT PAJAK', CURDATE(), CURTIME(), @awal, '')
            """, new() { ["user"] = userId, ["komputer"] = workstation, ["awal"] = range });
        await work.CommitAsync();
        var name = $"Coretax_FakturKeluaran {range}.xml";
        return new TaxExportFile(name, "<?xml version=\"1.0\" encoding=\"utf-8\" ?>" + root.ToString(SaveOptions.DisableFormatting), invoices.Count);
    }

    private static XElement TaxInvoice(Dictionary<string, object> invoice, string trxCode, string tin, string sellerId, string reference, XElement goods)
    {
        var nik = Text(invoice["NIK"]);
        var registered = Text(invoice["bNonNPWP"]) == "0";
        string buyerTin = "", document = "", buyerId = "", country = "IDN";
        XElement? documentNumber = null;
        if (registered && nik != "")
        {
            buyerTin = Tin(nik);
            document = "TIN";
            documentNumber = new XElement("BuyerDocumentNumber");
            buyerId = buyerTin + Text(invoice["IDTKU"]);
        }
        else if (nik != "")
        {
            // Pembeli tanpa NPWP: NIK, atau paspor dengan format "NEGARA:nomor".
            buyerTin = "0000000000000000";
            var colon = nik.IndexOf(':');
            if (colon > 0)
            {
                country = nik[..colon];
                document = "Passport";
                documentNumber = new XElement("BuyerDocumentNumber", nik[(colon + 1)..].Trim());
            }
            else
            {
                document = "National ID";
                documentNumber = new XElement("BuyerDocumentNumber", nik.Trim());
            }

            buyerId = "000000";
        }
        else if (registered)
        {
            buyerTin = Tin(Text(invoice["NPWP"]));
            document = "TIN";
            documentNumber = new XElement("BuyerDocumentNumber");
            buyerId = buyerTin + Text(invoice["IDTKU"]);
        }

        return new XElement("TaxInvoice",
            new XElement("TaxInvoiceDate", Date(invoice["TglForm"]).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            new XElement("TaxInvoiceOpt", "Normal"),
            new XElement("TrxCode", trxCode),
            Optional("AddInfo", Text(invoice["KodeAddInfoRef"])),
            Optional("CustomDoc", trxCode == "08" ? "-" : ""),
            new XElement("CustomDocMonthYear"),
            Optional("RefDesc", reference),
            Optional("FacilityStamp", Text(invoice["KodeFacilityRef"])),
            new XElement("SellerIDTKU", sellerId.Trim()),
            new XElement("BuyerTin", buyerTin.Trim()),
            new XElement("BuyerDocument", document),
            new XElement("BuyerCountry", country),
            documentNumber,
            new XElement("BuyerName", Text(invoice["NamaPajak"])),
            new XElement("BuyerAdress", Text(invoice["AlamatPajak"])),
            new XElement("BuyerEmail", Text(invoice["Email"])),
            new XElement("BuyerIDTKU", buyerId),
            goods);
    }

    private static XElement GoodService(Dictionary<string, object> item, List<(string Kode, string Tag)> units, decimal rate, decimal factor,
        bool inclusive, bool bySmallUnit, TaxExportRequest request)
    {
        var quantity = Number(item["Qty"]);
        var price = Number(item["HargaSatuan"]);
        var discount = Number(item["DiskonRp"]);
        var totalDiscount = Number(item["NETDiskonItem"]) + Number(item["NETDiskonFaktur"]);
        var unit = Text(item["Satuan"]);
        if (bySmallUnit && !Same(unit, Text(item["Satuan1"])))
        {
            var divisor = Number(item["QtyBagi1"]) is var d && d != 0 ? d : 1;
            price /= divisor;
            discount /= divisor;
        }

        var unitCode = FindUnit(units, unit);
        if (unitCode == "")
        {
            (unitCode, var from, var to) = ConvertUnit(item, units, quantity);
            quantity = quantity * to / from;
            price = price * from / to;
            discount = discount * from / to;
        }

        if (inclusive)
        {
            var divider = 100 + rate * factor;
            price = price * 100 / divider;
            discount = discount * 100 / divider;
            totalDiscount = totalDiscount * 100 / divider;
        }

        quantity = Round(quantity);
        price = Round(price);
        discount = Round(discount);
        totalDiscount = Round(totalDiscount);
        var taxBase = Round(quantity * price);
        var otherBase = Round((quantity * price - totalDiscount) * factor);
        if (taxBase < 0 && Number(item["JumlahHarga"]) == 0)
        {
            totalDiscount = quantity * price;
            taxBase = otherBase = 0;
        }

        if (otherBase < 0 && totalDiscount > taxBase && discount >= price)
        {
            totalDiscount = taxBase;
            otherBase = 0;
        }

        var name = Text(item["NamaBarang"]);
        if (request.LongName)
        {
            var id = CultureInfo.GetCultureInfo("id-ID");
            name += $" sebanyak {quantity.ToString("0.##", CultureInfo.InvariantCulture)} {unit} dengan harga jual sebesar Rp {price.ToString("#,##0.##", id)} per {unit}"
                + (discount != 0 ? $" dan diskon sebesar Rp {discount.ToString("#,##0.##", id)} per {unit}" : "");
        }

        if (request.Uppercase) name = name.ToUpperInvariant();
        var code = Text(item["CodeBrgJasaRef"]);
        return new XElement("GoodService",
            new XElement("Opt", Text(item["Opt"])),
            new XElement("Code", code.Length == 6 ? code : "000000"),
            new XElement("Name", name),
            new XElement("Unit", unitCode),
            new XElement("Price", Amount(price)),
            new XElement("Qty", Amount(quantity)),
            new XElement("TotalDiscount", Amount(totalDiscount)),
            new XElement("TaxBase", Amount(taxBase)),
            new XElement("OtherTaxBase", AmountOrZero(otherBase)),
            new XElement("VATRate", Plain(rate)),
            new XElement("VAT", AmountOrZero(Round(otherBase * rate / 100))),
            new XElement("STLGRate", "0"),
            new XElement("STLG", "0"));
    }

    /// <summary>Satuan tidak dikenal Coretax: konversi ke satuan barang yang dikenal (clsKonversiUnit).</summary>
    private static (string Code, decimal From, decimal To) ConvertUnit(Dictionary<string, object> item, List<(string Kode, string Tag)> units, decimal quantity)
    {
        var sizes = new[] { 1m, Number(item["Qty2"]), Number(item["Qty2"]) * Number(item["Qty3"]), Number(item["Qty2"]) * Number(item["Qty3"]) * Number(item["Qty4"]) };
        var names = new[] { Text(item["Satuan1"]), Text(item["Satuan2"]), Text(item["Satuan3"]), Text(item["Satuan4"]) };
        var current = Array.FindIndex(names, n => Same(n, Text(item["Satuan"])));
        var from = current < 0 ? 1 : sizes[current];
        // Satuan terbesar didahulukan, seperti urutan query desktop.
        for (var level = 3; level >= 0; level--)
        {
            var code = FindUnit(units, names[level]);
            if (code == "") continue;
            // Konversi ke satuan lebih kecil ditolak bila hasil bagi qty tidak habis dua desimal.
            if (current > level && from != 0 && Math.Truncate(quantity / from * 100) / 100 != quantity / from) break;
            return from == 0 || sizes[level] == 0 ? (code, 1, 1) : (code, from, sizes[level]);
        }

        return ("UM.0033", 1, 1);
    }

    private static string FindUnit(List<(string Kode, string Tag)> units, string name) =>
        name == "" ? "" : units.FirstOrDefault(u => u.Tag.Contains($"|{name}|", StringComparison.OrdinalIgnoreCase)).Kode ?? "";

    /// <summary>Baris daftar: yang sudah disimpan, ditambah faktur/retur kena PPN yang belum.</summary>
    private static async Task<List<Dictionary<string, object>>> ReadAsync(Work work, int year, int month, bool input)
    {
        Require(year is > 1999 and < 2100 && month is >= 1 and <= 12, "Periode tidak benar.");
        var from = new DateTime(year, month, 1);
        var period = new Dictionary<string, object?> { ["from"] = from, ["to"] = from.AddMonths(1).AddDays(-1) };
        if (input) return await ReadInputAsync(work, period);

        const string kurs = "IFNULL((SELECT k.KursMU FROM tbkurspajak k WHERE k.KodeMU=f.KodeMU AND f.TglForm BETWEEN k.TglDari AND k.TglSampai LIMIT 1),1)";
        const string detail = """
            LEFT JOIN (SELECT i.NoForm, x.bPPNDibebaskan, x.KetTambahan FROM tbfakturjual h
                JOIN tbfakturjual_item i ON i.NoForm=h.NoForm JOIN tbbarang b ON b.Kode=i.KodeBarang AND b.bPajakJual='1'
                JOIN tbbarang_detppn x ON x.KodeBarang=b.Kode JOIN tbkettambahandetailppn t ON t.KodeRef=x.KetTambahan
                WHERE h.TipeForm='FJ' AND h.TotalPajak<>0 AND h.TglForm BETWEEN @from AND @to GROUP BY i.NoForm) d ON d.NoForm=f.NoForm
            """;
        const string customer = "c.Nama Pelanggan, IFNULL(c.NamaPajak,'') NamaPajak, IFNULL(c.NPWP,'') NPWP, IFNULL(c.NIK,'') NIK";

        string Saved(string type, string table, string sign, string condition) => $"""
            SELECT p.TipeForm, p.NoForm, f.TglForm, {customer}, IFNULL(p.NoFakturPajak,'') NoFakturPajak, p.KodeMU, p.KursPajak,
              p.DPPRp, p.PPNRp, {sign}f.DPP*p.KursPajak FakturDPP, {sign}f.TotalPajak*p.KursPajak FakturPPN,
              IFNULL(p.NoTeretur,'') NoTeretur, p.TglTeretur, IFNULL(p.bPPNDibebaskan,'') bPPNDibebaskan, IFNULL(p.KetTambahan,'') KetTambahan,
              p.bCetak, '1' Tersimpan, '' NotaPemasok
            FROM tbfakturpajak p JOIN {table} f ON f.NoForm=p.NoForm JOIN tbpelanggan c ON c.Kode=f.KodePelanggan
            WHERE p.Kelompok='K' AND p.TipeForm='{type}' AND f.KodePajak IS NOT NULL {condition} AND f.TglForm BETWEEN @from AND @to
            """;

        var invoices = $"""
            SELECT 'FJ' TipeForm, f.NoForm, f.TglForm, {customer}, '' NoFakturPajak, f.KodeMU, {kurs} KursPajak,
              f.DPP*{kurs} DPPRp, f.TotalPajak*{kurs} PPNRp, f.DPP*{kurs} FakturDPP, f.TotalPajak*{kurs} FakturPPN,
              '' NoTeretur, CAST('9999-12-31' AS DATE) TglTeretur, IFNULL(d.bPPNDibebaskan,'') bPPNDibebaskan, IFNULL(d.KetTambahan,'') KetTambahan,
              '0' bCetak, '0' Tersimpan, '' NotaPemasok
            FROM tbfakturjual f JOIN tbpelanggan c ON c.Kode=f.KodePelanggan {detail}
            WHERE f.TipeForm='FJ' AND f.TotalPajak>0 AND IFNULL(f.Catatan,'')<>'PENDING' AND f.TglForm BETWEEN @from AND @to
              AND NOT EXISTS (SELECT 1 FROM tbfakturpajak p WHERE p.TipeForm='FJ' AND p.NoForm=f.NoForm)
            """;
        var returns = $"""
            SELECT 'RJ' TipeForm, f.NoForm, f.TglForm, {customer}, '' NoFakturPajak, f.KodeMU, {kurs} KursPajak,
              -f.DPP*{kurs} DPPRp, -f.TotalPajak*{kurs} PPNRp, -f.DPP*{kurs} FakturDPP, -f.TotalPajak*{kurs} FakturPPN,
              IFNULL(o.NoFakturPajak,'') NoTeretur, IFNULL(o.TglForm, CAST('9999-12-31' AS DATE)) TglTeretur, '' bPPNDibebaskan, '' KetTambahan,
              '0' bCetak, '0' Tersimpan, '' NotaPemasok
            FROM tbreturjual f JOIN tbpelanggan c ON c.Kode=f.KodePelanggan
            LEFT JOIN tbfakturpajak o ON o.NoForm=f.FJ_Teretur AND o.TipeForm='FJ'
            WHERE f.TotalPajak>0 AND IFNULL(f.Catatan,'')<>'PENDING' AND f.TglForm BETWEEN @from AND @to
              AND NOT EXISTS (SELECT 1 FROM tbfakturpajak p WHERE p.TipeForm='RJ' AND p.NoForm=f.NoForm)
            """;

        return await work.Rows(
            $"{Saved("FJ", "tbfakturjual", "", "AND f.TipeForm='FJ'")} UNION ALL {invoices} UNION ALL {Saved("RJ", "tbreturjual", "-", "")} UNION ALL {returns} ORDER BY TipeForm, TglForm, NoForm",
            period);
    }

    private static async Task<List<Dictionary<string, object>>> ReadInputAsync(Work work, Dictionary<string, object?> period)
    {
        var company = await work.Row("SELECT SettingLain FROM tbumum LIMIT 1");
        // Pilihan perusahaan: pajak masukan dihitung per tanggal faktur pemasok.
        var date = company is not null && Text(company["SettingLain"]).Contains("FPMTglPemasok", StringComparison.OrdinalIgnoreCase) ? "f.TglPemasok" : "f.TglForm";
        const string kurs = "IFNULL((SELECT k.KursMU FROM tbkurspajak k WHERE k.KodeMU=f.KodeMU AND f.TglForm BETWEEN k.TglDari AND k.TglSampai LIMIT 1),1)";
        const string supplier = "c.Nama Pelanggan, IFNULL(c.NamaPajak,'') NamaPajak, IFNULL(c.NPWP,'') NPWP, '' NIK";
        const string none = "'' bPPNDibebaskan, '' KetTambahan";

        string Saved(string type, string table, string sign, string number, string note, string condition) => $"""
            SELECT p.TipeForm, p.NoForm, p.TglForm, {supplier}, IFNULL({number},'') NoFakturPajak, p.KodeMU, p.KursPajak,
              p.DPPRp, p.PPNRp, {sign}f.DPP*p.KursPajak FakturDPP, {sign}f.TotalPajak*p.KursPajak FakturPPN,
              IFNULL(p.NoTeretur,'') NoTeretur, p.TglTeretur, {none}, p.bCetak, '1' Tersimpan, {note} NotaPemasok
            FROM tbfakturpajak p JOIN {table} f ON f.NoForm=p.NoForm JOIN tbpemasok c ON c.Kode=f.KodePemasok
            WHERE p.Kelompok='M' AND p.TipeForm='{type}' {condition} AND p.TglForm BETWEEN @from AND @to
            """;

        var invoices = $"""
            SELECT 'FB' TipeForm, f.NoForm, {date} TglForm, {supplier}, IFNULL(f.NoFakturPajak,'') NoFakturPajak, f.KodeMU, {kurs} KursPajak,
              f.DPP*{kurs} DPPRp, f.TotalPajak*{kurs} PPNRp, f.DPP*{kurs} FakturDPP, f.TotalPajak*{kurs} FakturPPN,
              '' NoTeretur, CAST('9999-12-31' AS DATE) TglTeretur, {none}, '0' bCetak, '0' Tersimpan, IFNULL(f.NotaPemasok,'') NotaPemasok
            FROM tbfakturbeli f JOIN tbpemasok c ON c.Kode=f.KodePemasok
            WHERE f.TipeForm='FB' AND f.TotalPajak>0 AND IFNULL(f.TipeKirim,'')<>'XL' AND {date} BETWEEN @from AND @to
              AND NOT EXISTS (SELECT 1 FROM tbfakturpajak p WHERE p.TipeForm='FB' AND p.NoForm=f.NoForm)
            """;
        var returns = $"""
            SELECT 'RB' TipeForm, f.NoForm, f.TglForm, {supplier}, '' NoFakturPajak, f.KodeMU, {kurs} KursPajak,
              -f.DPP*{kurs} DPPRp, -f.TotalPajak*{kurs} PPNRp, -f.DPP*{kurs} FakturDPP, -f.TotalPajak*{kurs} FakturPPN,
              IFNULL(o.NoFakturPajak, IFNULL(b.NoFakturPajak,'')) NoTeretur,
              IFNULL(o.TglForm, IFNULL(b.TglPemasok, CAST('9999-12-31' AS DATE))) TglTeretur, {none}, '0' bCetak, '0' Tersimpan, '' NotaPemasok
            FROM tbreturbeli f JOIN tbpemasok c ON c.Kode=f.KodePemasok
            LEFT JOIN tbfakturpajak o ON o.NoForm=f.FB_Teretur AND o.TipeForm='FB'
            LEFT JOIN tbfakturbeli b ON b.NoForm=f.FB_Teretur
            WHERE f.TotalPajak>0 AND f.TB_Teretur IS NULL AND f.TglForm BETWEEN @from AND @to
              AND NOT EXISTS (SELECT 1 FROM tbfakturpajak p WHERE p.TipeForm='RB' AND p.NoForm=f.NoForm)
            """;

        return await work.Rows(
            $"{Saved("FB", "tbfakturbeli", "", "f.NoFakturPajak", "IFNULL(f.NotaPemasok,'')", "AND f.TipeForm='FB'")} UNION ALL {invoices} " +
            $"UNION ALL {Saved("RB", "tbreturbeli", "-", "p.NoFakturPajak", "''", "")} UNION ALL {returns} ORDER BY TipeForm, NoForm",
            period);
    }

    private static TaxInvoiceRow Row(Dictionary<string, object> r)
    {
        var saved = Text(r["Tersimpan"]) == "1";
        var dpp = Number(r["DPPRp"]);
        var ppn = Number(r["PPNRp"]);
        return new TaxInvoiceRow(Text(r["TipeForm"]), Text(r["NoForm"]), Date(r["TglForm"]), Text(r["Pelanggan"]), Text(r["NamaPajak"]), Text(r["NPWP"]),
            Text(r["NIK"]), Text(r["NoFakturPajak"]), dpp, ppn, saved,
            saved && (Math.Abs(dpp - Number(r["FakturDPP"])) >= 0.01m || Math.Abs(ppn - Number(r["FakturPPN"])) >= 0.01m),
            (int)Number(r["bCetak"]), Text(r["NotaPemasok"]));
    }

    private static string Tin(string value)
    {
        var digits = value.Replace("-", "").Replace(".", "").Trim();
        return digits.Length == 15 ? "0" + digits : digits;
    }

    private static XElement Optional(string name, string value) => value == "" ? new XElement(name) : new XElement(name, value);
    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    private static string Plain(decimal value) => ((double)value).ToString("G", CultureInfo.InvariantCulture);
    // Bentuk angka mengikuti file XML TokoPro: dua desimal, dan "0" untuk DPP nilai lain atau PPN yang nol.
    private static string Amount(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);
    private static string AmountOrZero(decimal value) => value == 0 ? "0" : Amount(value);
    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static decimal Number(object value) => value is DBNull || Text(value) == "" ? 0 : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    private static DateTime Date(object value) => Convert.ToDateTime(value, CultureInfo.InvariantCulture).Date;

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new PurchaseRejectedException(message);
    }
}
