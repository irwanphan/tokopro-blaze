namespace TokoProBlaze.Blazor.Features.Pajak.Models;

public sealed record TaxPeriod(DateTime Dari, DateTime Sampai);
public sealed record TaxRate(string KodeMU, decimal Kurs);
