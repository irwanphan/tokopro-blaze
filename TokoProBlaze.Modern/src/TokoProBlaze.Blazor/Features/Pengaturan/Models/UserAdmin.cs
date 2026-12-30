using TokoProBlaze.Blazor.Features.Keuangan.Models;

namespace TokoProBlaze.Blazor.Features.Pengaturan.Models;

public sealed record HakNode(string Label, string Tag, int Depth);
public sealed record UserRights(List<string> Akses, List<string> Baru, List<string> Ubah, List<string> Hapus, List<string> Cetak);
public sealed record UserListItem(string IdUser, string Nama, string Tingkat, bool NonAktif);
public sealed record UserAdminOptions(List<UserListItem> Users, List<string> Divisi, List<CashAccount> Akun, List<string> KodeHarga,
    List<HakNode> Akses, List<HakNode> Data, UserRights Dimiliki, bool SayaSupervisor);
public sealed record UserDraft(string IdUser, string Nama, string Tingkat, string Password, string Divisi, string NamaPc,
    int MaxCetak, bool NonAktif, UserRights Hak, List<string> Akun, List<string> KodeHarga, string? SalinDari = null);
public sealed record StoredUser(UserDraft Draft, string? Halangan, string Versi);
