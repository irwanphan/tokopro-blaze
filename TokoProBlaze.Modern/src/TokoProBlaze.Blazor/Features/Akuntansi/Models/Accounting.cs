namespace TokoProBlaze.Blazor.Features.Akuntansi.Models;

public sealed record AccountOption(string Kode, string Nama);

public sealed record TrialRow(string Kode, string Nama, bool Anak, bool Induk, decimal Debet, decimal Kredit);
public sealed record TrialBalance(List<TrialRow> Rows, decimal TotalDebet, decimal TotalKredit);

public sealed record BalanceRow(string TipeKode, string Tipe, bool Aktiva, string Induk, string Kode, string Nama, decimal Jumlah);
public sealed record BalanceSheet(List<BalanceRow> Rows, decimal TotalAktiva, decimal TotalPasiva);

/// <summary>Jumlah = kredit dikurangi debet: pendapatan positif, biaya negatif.</summary>
public sealed record ProfitRow(string KodeLR, string NamaLR, string Label, string Kode, string Nama, decimal Jumlah);
public sealed record ProfitLoss(List<ProfitRow> Rows);
public sealed record PeriodicRow(string KodeLR, string NamaLR, string Label, string LabelUrut, string Kode, string Nama, bool Hpp,
    decimal JumlahHpp, decimal Jumlah, decimal JumlahHidden, decimal JumlahTot);
public sealed record PeriodicProfit(List<PeriodicRow> Rows);
public sealed record RecapRow(string Kelompok, string Nama, List<int> Jumlah, List<decimal> Total);
public sealed record Recap(List<string> MataUang, List<RecapRow> Rows);
public sealed record WorksheetRow(string Kode, string Nama, bool Induk, decimal[] Nilai);
public sealed record Worksheet(List<WorksheetRow> Rows, decimal[] Total, decimal Laba);

public sealed record LedgerLine(DateTime? Tanggal, string Ref, string Keterangan, decimal Debet, decimal Kredit, decimal Saldo);
public sealed record LedgerAccount(string Kode, string Nama, decimal SaldoAwal, decimal Debet, decimal Kredit, decimal SaldoAkhir, List<LedgerLine> Lines);
public sealed record Ledger(List<LedgerAccount> Accounts, bool Dipotong);

public sealed record ClosingMonth(int Bulan, bool SebelumAwal, bool Tutup, int Jurnal, int Penerimaan);
public sealed record ClosingStatus(int Tahun, int TahunAwal, string BelumTutup, string TerakhirTutup, List<ClosingMonth> Bulan);


public sealed record CashAmount(decimal Kas, decimal Bank, decimal Total);
/// <param name="Rincian">Baris rincian per akun; tidak ikut dijumlahkan.</param>
/// <param name="SetelahJumlah">TokoPro lama mencetaknya di bawah baris jumlah, walau tetap ikut terjumlah (transfer rekening).</param>
public sealed record CashLine(string Uraian, bool Rincian, CashAmount Jumlah, bool SetelahJumlah = false);
public sealed record CashFlow(CashAmount Awal, List<CashLine> Masuk, CashAmount TotalMasuk,
    List<CashLine> Keluar, CashAmount TotalKeluar, CashAmount Akhir);

/// <param name="Jenis">0 akun, 1 modal awal, 2 subtotal, 3 modal akhir.</param>
public sealed record EquityRow(string Kode, string Nama, decimal Jumlah, int Jenis);
public sealed record EquityChanges(List<EquityRow> Rows);

public sealed record JournalLine(string KodeAkun, string Keterangan, decimal Debet, decimal Kredit);
public sealed record JournalDraft(string NoForm, DateTime TglForm, string Catatan, List<JournalLine> Items);
public sealed record StoredJournal(JournalDraft Draft, bool Otomatis, int Versi);
public sealed record JournalRow(string NoForm, DateTime TglForm, decimal Total, string Catatan, bool Otomatis);
