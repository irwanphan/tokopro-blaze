using TokoProBlaze.Api.Auth;
using TokoProBlaze.Infrastructure;

namespace TokoProBlaze.Api.Endpoints;

public static class DocumentEndpoints
{
    public static void MapDocument(this RouteGroupBuilder api)
    {
        api.MapGet("/documents/{type}", async (string type, string? q, HttpContext http, LegacyMySqlDocumentRepository repository, CancellationToken cancellationToken) =>
            LegacyMySqlDocumentRepository.Supports(type)
                ? Results.Ok(await repository.SearchAsync(type, q, http.CanSeePrices(), cancellationToken))
                : Results.NotFound()).WithName("SearchDocuments");

        api.MapGet("/documents/{type}/detail", async (string type, string noForm, HttpContext http, LegacyMySqlDocumentRepository repository, CancellationToken cancellationToken) =>
            LegacyMySqlDocumentRepository.Supports(type) && await repository.GetAsync(type, noForm, http.CanSeePrices(), cancellationToken) is { } document
                ? Results.Ok(document)
                : Results.NotFound()).WithName("GetDocument");
    }
}
