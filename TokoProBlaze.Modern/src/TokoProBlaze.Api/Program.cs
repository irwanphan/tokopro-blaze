using Microsoft.AspNetCore.DataProtection;
using TokoProBlaze.Api;
using TokoProBlaze.Api.Auth;
using TokoProBlaze.Api.Endpoints;
using TokoProBlaze.Application.Customers;
using TokoProBlaze.Application.Products;
using TokoProBlaze.Application.Suppliers;
using TokoProBlaze.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
var dataFolder = new DataFolder(builder.Configuration["DataFolder"] is { Length: > 0 } configuredData
    ? Path.GetFullPath(configuredData)
    : Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
builder.Services.AddSingleton(dataFolder);
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<DatabaseRegistry>();
builder.Services.AddScoped<ICustomerRepository>(serviceProvider =>
{
    var connectionString = serviceProvider.Connection();

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return new FallbackCustomerRepository();
    }

    return new LegacyMySqlCustomerRepository(connectionString);
});
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IProductRepository>(serviceProvider =>
{
    var connectionString = serviceProvider.Connection();

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return new FallbackProductRepository();
    }

    return new LegacyMySqlProductRepository(connectionString);
});
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ISupplierRepository>(serviceProvider =>
{
    var connectionString = serviceProvider.Connection();

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return new FallbackSupplierRepository();
    }

    return new LegacyMySqlSupplierRepository(connectionString);
});
builder.Services.AddScoped<ISupplierService, SupplierService>();
builder.Services.AddScoped<LegacyMySqlDocumentRepository>(serviceProvider =>
    new LegacyMySqlDocumentRepository(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlRefundWriter(
        serviceProvider.Connection()));
builder.Services.AddSingleton(serviceProvider => new PerDatabase<PriceScheduleStore>(database => new PriceScheduleStore(
    Scoped(serviceProvider.GetRequiredService<IConfiguration>()["PriceSchedule:Folder"]
        ?? Path.Combine(dataFolder.Root, "XLSX", "PriceList"), database),
    database.ConnectionString)));
builder.Services.AddScoped(serviceProvider => serviceProvider.GetRequiredService<PerDatabase<PriceScheduleStore>>()
    .For(Required(serviceProvider)));
builder.Services.AddHostedService<TokoProBlaze.Api.Services.PriceScheduleService>();
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPriceList(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAccountWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlCreditNoteWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlDownPaymentWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlGiroWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAssets(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAssetWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlOpeningInvoiceWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlOpeningCashWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlOpeningStockWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlCompanyInfo(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPreferences(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    return new LegacyMySqlUserAdmin(serviceProvider.Connection(), LegacyPasswordCipher.Create(
        configuration["TOKOPRO_PASSWD_PASSPHRASE"], configuration["TOKOPRO_PASSWD_SALT"], configuration["TOKOPRO_PASSWD_IV"]));
});
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlDebitNoteWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlCashBalance(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAccountTransferWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlUserRepository(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPurchaseRepository(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesRepository(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPurchaseWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPurchaseLookup(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesLookup(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlReceiptWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPaymentWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPurchaseReturnWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesReturnWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesOrderWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPurchaseOrderWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlGoodsReceiptWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesDetails(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPurchaseDetails(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSummaryReports(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlFinanceDetails(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSampleWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPromoWriter(
        serviceProvider.Connection()));
builder.Services.AddSingleton(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var folder = configuration["Backup:Folder"];
    return new PerDatabase<BackupJob>(database => new BackupJob(
        database.ConnectionString,
        Scoped(string.IsNullOrWhiteSpace(folder) ? Path.Combine(dataFolder.Root, "backup") : folder, database),
        configuration["Backup:MysqlDump"]));
});
builder.Services.AddScoped(serviceProvider => serviceProvider.GetRequiredService<PerDatabase<BackupJob>>()
    .For(Required(serviceProvider)));
builder.Services.AddSingleton(new PerDatabase<CostRecalculationJob>(database => new CostRecalculationJob(database.ConnectionString)));
builder.Services.AddScoped(serviceProvider => serviceProvider.GetRequiredService<PerDatabase<CostRecalculationJob>>()
    .For(Required(serviceProvider)));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPostingCheck(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlWaybillWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlDeliveryWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlTransferWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlConsignmentReturnWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlConsignmentWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAssemblingWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlExchangeWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAdjustmentWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlCashWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlCollectionWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAccountingReports(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlClosingWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlJournalWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPrinting(
        serviceProvider.Connection(),
        PrintLayoutFolder.Resolve(serviceProvider.GetRequiredService<IConfiguration>(), builder.Environment.ContentRootPath)));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPeriodWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlLogEvents(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlExpiry(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlItemWarehouse(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPins(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlMasterImport(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlTaxWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlTaxInvoiceWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesReports(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPayableReports(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlInventoryReports(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlCostReports(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlOpnameWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlItemUseWriter(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlWarehouseStock(
        serviceProvider.Connection()));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlReferenceData(
        serviceProvider.Connection()));
// Kunci disimpan bersama data, supaya password database yang tersimpan tetap terbaca setelah program diganti.
builder.Services.AddDataProtection()
    .SetApplicationName("TokoProBlaze.Api")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataFolder.Root, "keys")));
builder.Services.AddSingleton<ApiToken>();
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapAuth();
app.MapDatabases();
app.MapHealth();

// Persetujuan melewati Periode Transaksi dikirim per permintaan. Pratinjau tidak menyimpan, jadi tidak diperiksa.
app.Use(async (context, next) =>
{
    var period = TransactionPeriod.Begin(context.Request.Headers.ContainsKey("X-Lanjut-Periode")
        || context.Request.Path.Value?.EndsWith("/preview", StringComparison.Ordinal) == true);
    context.Response.OnStarting(() =>
    {
        if (period.Blocked) context.Response.Headers["X-Periode-Ditolak"] = "1";
        return Task.CompletedTask;
    });
    await next();
});

var api = app.MapGroup("/api").RequireToken();
api.MapDocument();
api.MapPurchase();
api.MapSales();
api.MapSalesReports();
api.MapPayableReports();
api.MapInventoryReports();
api.MapCostReports();
api.MapSalesInput();
api.MapReceipts();
api.MapPayments();
api.MapPurchaseReturns();
api.MapSalesReturns();
api.MapSalesOrders();
api.MapPurchaseOrders();
api.MapGoodsReceipts();
api.MapDeliveries();
api.MapWaybills();
api.MapPostingChecks();
api.MapLogEvents();
api.MapExtras();
api.MapBackup();
api.MapPeriod();
api.MapSalesDetails();
api.MapPurchaseDetails();
api.MapFinanceDetails();
api.MapSummaryReports();
api.MapSamples();
api.MapPromos();
api.MapTransfers();
api.MapAdjustments();
api.MapExchanges();
api.MapAssemblings();
api.MapConsignments();
api.MapConsignmentReturns();
api.MapOpnames();
api.MapItemUses();
api.MapWarehouseStock();
api.MapReferenceData();
api.MapCash();
api.MapGiro();
api.MapAssets();
api.MapOpeningInvoices();
api.MapOpeningCash();
api.MapOpeningStock();
api.MapDownPayments();
api.MapRefunds();
api.MapCreditNotes();
api.MapDebitNotes();
api.MapUserAdmin();
api.MapPreferences();
api.MapCompanyInfo();
api.MapAccounts();
api.MapPriceList();
api.MapCashBalance();
api.MapAccountTransfers();
api.MapCollections();
api.MapAccounting();
api.MapJournal();
api.MapTax();
api.MapPrint();
api.MapTaxInvoices();
api.MapMaster();

app.Run();

// Database "default" memakai folder lama; yang lain punya subfolder sendiri.
static string Scoped(string folder, DatabaseEntry database) =>
    database.Id == DatabaseRegistry.DefaultId ? folder : Path.Combine(folder, database.Id);

// Tanpa database, endpoint sudah ditolak oleh pemeriksa token; ini hanya supaya pembuatannya tidak gagal.
static DatabaseEntry Required(IServiceProvider services) =>
    services.CurrentDatabase() ?? new DatabaseEntry("none", "", "");

