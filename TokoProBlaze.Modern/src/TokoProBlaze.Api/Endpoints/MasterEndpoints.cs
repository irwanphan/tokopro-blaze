using TokoProBlaze.Application.Customers;
using TokoProBlaze.Application.Products;
using TokoProBlaze.Application.Suppliers;

namespace TokoProBlaze.Api.Endpoints;

public static class MasterEndpoints
{
    public static void MapMaster(this RouteGroupBuilder api)
    {
        api.MapGet("/customers", async (string? q, ICustomerService customerService, CancellationToken cancellationToken) =>
        {
            var customers = await customerService.GetCustomersAsync(q, cancellationToken);
            return Results.Ok(customers);
        }).WithName("GetCustomers");

        api.MapGet("/customers/page", async (string? q, int page, int pageSize, ICustomerService customerService, CancellationToken cancellationToken) =>
        {
            var currentPage = page < 1 ? 1 : page;
            var currentPageSize = pageSize is < 1 or > 200 ? 20 : pageSize;
            var customers = await customerService.GetCustomersAsync(q, cancellationToken);
            var totalItems = customers.Count;
            var totalPages = totalItems == 0 ? 1 : (int)Math.Ceiling(totalItems / (double)currentPageSize);
            if (currentPage > totalPages)
            {
                currentPage = totalPages;
            }

            var items = customers
                .Skip((currentPage - 1) * currentPageSize)
                .Take(currentPageSize)
                .ToArray();

            return Results.Ok(new
            {
                page = currentPage,
                pageSize = currentPageSize,
                totalItems,
                totalPages,
                items
            });
        }).WithName("GetCustomersPaged");

        api.MapGet("/customers/detail", async (string code, ICustomerService customerService, CancellationToken cancellationToken) =>
        {
            var customer = await customerService.GetCustomerByCodeAsync(code, cancellationToken);
            return customer is null ? Results.NotFound() : Results.Ok(customer);
        }).WithName("GetCustomerByCode");

        api.MapGet("/products", async (string? q, IProductService productService, CancellationToken cancellationToken) =>
        {
            var products = await productService.GetProductsAsync(q, cancellationToken);
            return Results.Ok(products);
        }).WithName("GetProducts");

        api.MapGet("/products/page", async (string? q, int page, int pageSize, IProductService productService, CancellationToken cancellationToken) =>
        {
            var currentPage = page < 1 ? 1 : page;
            var currentPageSize = pageSize is < 1 or > 200 ? 20 : pageSize;
            var products = await productService.GetProductsAsync(q, cancellationToken);
            var totalItems = products.Count;
            var totalPages = totalItems == 0 ? 1 : (int)Math.Ceiling(totalItems / (double)currentPageSize);
            if (currentPage > totalPages)
            {
                currentPage = totalPages;
            }

            var items = products
                .Skip((currentPage - 1) * currentPageSize)
                .Take(currentPageSize)
                .ToArray();

            return Results.Ok(new
            {
                page = currentPage,
                pageSize = currentPageSize,
                totalItems,
                totalPages,
                items
            });
        }).WithName("GetProductsPaged");

        api.MapGet("/products/detail", async (string code, IProductService productService, CancellationToken cancellationToken) =>
        {
            var product = await productService.GetProductByCodeAsync(code, cancellationToken);
            return product is null ? Results.NotFound() : Results.Ok(product);
        }).WithName("GetProductByCode");

        api.MapPost("/products", async (ProductCreateCommand body, IProductService productService, CancellationToken cancellationToken) =>
        {
            var result = await productService.CreateProductAsync(body, cancellationToken);
            if (result.Ok && result.Product is not null)
            {
                return Results.Created($"/api/products/detail?code={Uri.EscapeDataString(result.Product.Code)}", result.Product);
            }

            return result.Error switch
            {
                ProductSaveError.Validation => Results.BadRequest(new { message = result.Message }),
                ProductSaveError.DuplicateCode => Results.Conflict(new { message = result.Message }),
                _ => Results.StatusCode(500)
            };
        }).WithName("CreateProduct");

        api.MapPut("/products", async (string code, ProductUpdateCommand body, IProductService productService, CancellationToken cancellationToken) =>
        {
            var result = await productService.UpdateProductAsync(code, body, cancellationToken);
            if (result.Ok && result.Product is not null)
            {
                return Results.Ok(result.Product);
            }

            return result.Error switch
            {
                ProductSaveError.Validation => Results.BadRequest(new { message = result.Message }),
                ProductSaveError.NotFound => Results.NotFound(new { message = result.Message }),
                _ => Results.StatusCode(500)
            };
        }).WithName("UpdateProduct");

        api.MapGet("/suppliers", async (string? q, ISupplierService supplierService, CancellationToken cancellationToken) =>
        {
            var suppliers = await supplierService.GetSuppliersAsync(q, cancellationToken);
            return Results.Ok(suppliers);
        }).WithName("GetSuppliers");

        api.MapGet("/suppliers/page", async (string? q, int page, int pageSize, ISupplierService supplierService, CancellationToken cancellationToken) =>
        {
            var currentPage = page < 1 ? 1 : page;
            var currentPageSize = pageSize is < 1 or > 200 ? 20 : pageSize;
            var suppliers = await supplierService.GetSuppliersAsync(q, cancellationToken);
            var totalItems = suppliers.Count;
            var totalPages = totalItems == 0 ? 1 : (int)Math.Ceiling(totalItems / (double)currentPageSize);
            if (currentPage > totalPages)
            {
                currentPage = totalPages;
            }

            var items = suppliers
                .Skip((currentPage - 1) * currentPageSize)
                .Take(currentPageSize)
                .ToArray();

            return Results.Ok(new
            {
                page = currentPage,
                pageSize = currentPageSize,
                totalItems,
                totalPages,
                items
            });
        }).WithName("GetSuppliersPaged");

        api.MapGet("/suppliers/detail", async (string code, ISupplierService supplierService, CancellationToken cancellationToken) =>
        {
            var supplier = await supplierService.GetSupplierByCodeAsync(code, cancellationToken);
            return supplier is null ? Results.NotFound() : Results.Ok(supplier);
        }).WithName("GetSupplierByCode");
    }
}
