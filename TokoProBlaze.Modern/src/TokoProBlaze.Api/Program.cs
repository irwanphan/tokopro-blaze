using TokoProBlaze.Api;
using TokoProBlaze.Api.Auth;
using TokoProBlaze.Api.Endpoints;
using TokoProBlaze.Application.Customers;
using TokoProBlaze.Application.Products;
using TokoProBlaze.Application.Suppliers;
using TokoProBlaze.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddScoped<ICustomerRepository>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var connectionString = LegacyConnection.Resolve(configuration);

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return new FallbackCustomerRepository();
    }

    return new LegacyMySqlCustomerRepository(connectionString);
});
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IProductRepository>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var connectionString = LegacyConnection.Resolve(configuration);

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return new FallbackProductRepository();
    }

    return new LegacyMySqlProductRepository(connectionString);
});
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ISupplierRepository>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var connectionString = LegacyConnection.Resolve(configuration);

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return new FallbackSupplierRepository();
    }

    return new LegacyMySqlSupplierRepository(connectionString);
});
builder.Services.AddScoped<ISupplierService, SupplierService>();
builder.Services.AddScoped<LegacyMySqlDocumentRepository>(serviceProvider =>
    new LegacyMySqlDocumentRepository(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlRefundWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddSingleton(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    return new PriceScheduleStore(
        configuration["PriceSchedule:Folder"] ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "XLSX", "PriceList"),
        LegacyConnection.Resolve(configuration) ?? "");
});
if (!string.IsNullOrWhiteSpace(LegacyConnection.Resolve(builder.Configuration)))
{
    builder.Services.AddHostedService<TokoProBlaze.Api.Services.PriceScheduleService>();
}
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPriceList(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAccountWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlCreditNoteWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlDownPaymentWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlGiroWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAssets(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAssetWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlOpeningInvoiceWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlOpeningCashWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlOpeningStockWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlCompanyInfo(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPreferences(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    return new LegacyMySqlUserAdmin(LegacyConnection.Resolve(configuration) ?? "", LegacyPasswordCipher.Create(
        configuration["TOKOPRO_PASSWD_PASSPHRASE"], configuration["TOKOPRO_PASSWD_SALT"], configuration["TOKOPRO_PASSWD_IV"]));
});
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlDebitNoteWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlCashBalance(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAccountTransferWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlUserRepository(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPurchaseRepository(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesRepository(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPurchaseWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPurchaseLookup(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesLookup(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlReceiptWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPaymentWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPurchaseReturnWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesReturnWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesOrderWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPurchaseOrderWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlGoodsReceiptWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesDetails(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPurchaseDetails(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPurchaseSummaryReports(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlFinanceDetails(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSampleWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPromoWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddSingleton(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var folder = configuration["Backup:Folder"];
    return new BackupJob(
        LegacyConnection.Resolve(configuration) ?? "",
        string.IsNullOrWhiteSpace(folder) ? Path.Combine(serviceProvider.GetRequiredService<IWebHostEnvironment>().ContentRootPath, "App_Data", "backup") : folder,
        configuration["Backup:MysqlDump"]);
});
builder.Services.AddSingleton(serviceProvider =>
    new CostRecalculationJob(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPostingCheck(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlWaybillWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlDeliveryWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlTransferWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlConsignmentReturnWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlConsignmentWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAssemblingWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlExchangeWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAdjustmentWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlCashWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlCollectionWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlAccountingReports(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlClosingWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlJournalWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPrinting(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? "",
        PrintLayoutFolder.Resolve(serviceProvider.GetRequiredService<IConfiguration>(), builder.Environment.ContentRootPath)));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPeriodWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlLogEvents(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlExpiry(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlItemWarehouse(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPins(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlMasterImport(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlTaxWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlTaxInvoiceWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlSalesReports(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlPayableReports(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlInventoryReports(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlCostReports(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlOpnameWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlItemUseWriter(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlWarehouseStock(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddScoped(serviceProvider =>
    new LegacyMySqlReferenceData(
        LegacyConnection.Resolve(serviceProvider.GetRequiredService<IConfiguration>()) ?? ""));
builder.Services.AddDataProtection();
builder.Services.AddSingleton<ApiToken>();
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapAuth();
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
api.MapPurchaseSummaries();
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
