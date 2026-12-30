namespace TokoProBlaze.Blazor.Features.Pengaturan.Models;

public sealed record PostingField(string Kolom, string Label, int Bagian);
public sealed record AccountChoice(string Kode, string Nama);
public sealed record PostingSettings(List<PostingField> Fields, Dictionary<string, string> Values, List<AccountChoice> Accounts, string Versi);
public sealed record PostingDraft(Dictionary<string, string> Values, string Versi);
public sealed record SettingChoice(string Kode, string Nama);
public sealed record SettingField(string Kunci, string Label, string Grup, string Jenis, int Maks, string? Contoh, List<SettingChoice>? Pilihan, bool Terkunci);
public sealed record DefaultSettings(List<SettingField> Fields, Dictionary<string, string> Values, string Versi);
