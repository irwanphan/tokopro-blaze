using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using MudBlazor.Services;
using TokoProBlaze.Blazor.Components;
using TokoProBlaze.Blazor.Features.Akun.Services;
using TokoProBlaze.Blazor.Features.Laporan.Services;
using TokoProBlaze.Blazor.Features.Master.Services;
using TokoProBlaze.Blazor.Features.Inventori.Services;
using TokoProBlaze.Blazor.Features.Pembelian.Services;
using TokoProBlaze.Blazor.Features.Penjualan.Services;
using TokoProBlaze.Blazor.Features.Akuntansi.Services;
using TokoProBlaze.Blazor.Features.Keuangan.Services;
using TokoProBlaze.Blazor.Features.Umum.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    // Layout laporan dikirim dari browser ke server; batas bawaan 32 KB terlalu kecil.
    .AddHubOptions(options => options.MaximumReceiveMessageSize = 2 * 1024 * 1024);
builder.Services.AddScoped<LayoutFolder>();
builder.Services.AddScoped<ReportLayoutStore>();
builder.Services.AddScoped<TokoProBlaze.Blazor.Features.Cetak.Services.PrintLayouts>();
builder.Services.AddScoped<GridLayoutStore>();
builder.Services.AddHttpClient("api", (serviceProvider, client) =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    client.BaseAddress = new Uri(configuration["ApiBaseUrl"] ?? "http://localhost:5001");
});
AddApiClient(builder.Services, http => new DocumentApiClient(http));
AddApiClient(builder.Services, http => new CustomerApiClient(http));
AddApiClient(builder.Services, http => new ProductApiClient(http));
AddApiClient(builder.Services, http => new SupplierApiClient(http));
AddApiClient(builder.Services, http => new PurchaseApiClient(http));
AddApiClient(builder.Services, http => new SalesApiClient(http));
AddApiClient(builder.Services, http => new ReceiptApiClient(http));
AddApiClient(builder.Services, http => new PaymentApiClient(http));
AddApiClient(builder.Services, http => new PurchaseReturnApiClient(http));
AddApiClient(builder.Services, http => new SalesReturnApiClient(http));
AddApiClient(builder.Services, http => new SalesOrderApiClient(http));
AddApiClient(builder.Services, http => new PurchaseOrderApiClient(http));
AddApiClient(builder.Services, http => new GoodsReceiptApiClient(http));
AddApiClient(builder.Services, http => new DeliveryApiClient(http));
AddApiClient(builder.Services, http => new WaybillApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Penjualan.Services.PromoApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Penjualan.Services.SampleApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Penjualan.Services.SalesDetailApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Pembelian.Services.PurchaseDetailApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Umum.Services.SummaryReportApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Keuangan.Services.FinanceDetailApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Pengaturan.Services.PostingCheckApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Pengaturan.Services.LogApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Pengaturan.Services.PeriodApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Pengaturan.Services.BackupApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Pengaturan.Services.ExtraApiClient(http));
builder.Services.AddSingleton<TokoProBlaze.Blazor.Features.Pengaturan.Services.ImportedItems>();
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Inventori.Services.TransferApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Inventori.Services.AdjustmentApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Inventori.Services.ExchangeApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Inventori.Services.AssemblingApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Inventori.Services.ConsignmentApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Inventori.Services.ConsignmentReturnApiClient(http));
AddApiClient(builder.Services, http => new CashApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Inventori.Services.PriceListApiClient(http));
AddApiClient(builder.Services, http => new GiroApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Aset.Services.AssetApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.SaldoAwal.Services.OpeningInvoiceApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.SaldoAwal.Services.OpeningCashApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.SaldoAwal.Services.OpeningStockApiClient(http));
AddApiClient(builder.Services, http => new DownPaymentApiClient(http));
AddApiClient(builder.Services, http => new RefundApiClient(http));
AddApiClient(builder.Services, http => new CreditNoteApiClient(http));
AddApiClient(builder.Services, http => new DebitNoteApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Pengaturan.Services.UserAdminApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Pengaturan.Services.PreferenceApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Pengaturan.Services.CompanyInfoApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Akuntansi.Services.ChartOfAccountsApiClient(http));
AddApiClient(builder.Services, http => new CashBalanceApiClient(http));
AddApiClient(builder.Services, http => new AccountTransferApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Akuntansi.Services.JournalApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Pajak.Services.TaxApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Cetak.Services.PrintApiClient(http));
AddApiClient(builder.Services, http => new TokoProBlaze.Blazor.Features.Pajak.Services.TaxInvoiceApiClient(http));
AddApiClient(builder.Services, http => new SalesReportApiClient(http));
AddApiClient(builder.Services, http => new PayableReportApiClient(http));
AddApiClient(builder.Services, http => new InventoryReportApiClient(http));
AddApiClient(builder.Services, http => new CostReportApiClient(http));
AddApiClient(builder.Services, http => new OpnameApiClient(http));
AddApiClient(builder.Services, http => new ItemUseApiClient(http));
AddApiClient(builder.Services, http => new WarehouseStockApiClient(http));
AddApiClient(builder.Services, http => new ReferenceApiClient(http));
AddApiClient(builder.Services, http => new CollectionApiClient(http));
AddApiClient(builder.Services, http =>
{
    // Posting tutup buku satu bulan bisa jauh lebih lama dari batas bawaan 100 detik.
    http.Timeout = TimeSpan.FromMinutes(30);
    return new AccountingApiClient(http);
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.ReturnUrlParameter = "returnUrl";
        // Sama dengan umur token API.
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = false;
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddMudServices(config =>
{
    // Blazor Web App: @Body interaktif tidak selalu menjadi turunan MudPopoverProvider di pohon komponen.
    // Tanpa ini, MudDataGrid (menu filter / panel kolom) dapat melempar saat provider hanya sejajar di layout.
    config.PopoverOptions.CheckForPopoverProvider = false;
});
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapAuthEndpoints();
TokoProBlaze.Blazor.Features.Pengaturan.Services.SetupProxy.MapSetupProxy(app);
TokoProBlaze.Blazor.Features.Pengaturan.Services.BackupDownload.MapBackupDownload(app);
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .RequireAuthorization();

app.Run();

// Klien API dibuat per sambungan user, supaya membawa token login user itu.
static void AddApiClient<T>(IServiceCollection services, Func<HttpClient, T> create) where T : class =>
    services.AddTransient(serviceProvider =>
    {
        var handler = new TokoProBlaze.Blazor.Features.Pengaturan.Services.PeriodConfirmHandler(serviceProvider.GetRequiredService<Microsoft.JSInterop.IJSRuntime>())
        {
            InnerHandler = serviceProvider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler("api"),
        };
        // Handler dalam milik factory, jadi tidak ikut dibuang. Batas waktu mencakup lamanya dialog terbuka.
        var http = new HttpClient(handler, disposeHandler: false)
        {
            BaseAddress = new Uri(serviceProvider.GetRequiredService<IConfiguration>()["ApiBaseUrl"] ?? "http://localhost:5001"),
            Timeout = TimeSpan.FromMinutes(6),
        };
        var state = serviceProvider.GetRequiredService<AuthenticationStateProvider>()
            .GetAuthenticationStateAsync().GetAwaiter().GetResult();
        if (state.User.FindFirst(UserClaims.ApiToken)?.Value is { } token)
        {
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return create(http);
    });
