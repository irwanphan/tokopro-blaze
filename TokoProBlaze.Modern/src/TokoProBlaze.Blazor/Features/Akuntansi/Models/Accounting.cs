namespace TokoProBlaze.Blazor.Features.Akuntansi.Models;

public sealed record AccountOption(string Kode, string Nama);

public sealed record TrialRow(string Kode, string Nama, bool Anak, bool Induk, decimal Debet, decimal Kredit);
public sealed record TrialBalance(List<TrialRow> Rows, decimal TotalDebet, decimal TotalKredit);

public sealed record BalanceRow(string TipeKode, string Tipe, bool Aktiva, string Induk, string Kode, string Nama, decimal Jumlah);
public sealed record BalanceSheet(List<BalanceRow> Rows, decimal TotalAktiva, decimal TotalPasiva);

/// <summary>Jumlah = kredit dikurangi debet: pendapatan positif, biaya negatif.</summary>
public sealed record ProfitRow(string KodeLR, string NamaLR, string Label, string Kode, string Nama, decimal Jumlah);
public sealed record ProfitLoss(List<ProfitRow> Rows);

public sealed record LedgerLine(DateTime? Tanggal, string Ref, string Keterangan, decimal Debet, decimal Kredit, decimal Saldo);
public sealed record LedgerAccount(string Kode, string Nama, decimal SaldoAwal, decimal Debet, decimal Kredit, decimal SaldoAkhir, List<LedgerLine> Lines);
public sealed record Ledger(List<LedgerAccount> Accounts, bool Dipotong);

public sealed record ClosingMonth(int Bulan, bool SebelumAwal, bool Tutup, int Jurnal, int Penerimaan);
public sealed record ClosingStatus(int Tahun, int TahunAwal, string BelumTutup, string TerakhirTutup, List<ClosingMonth> Bulan);
