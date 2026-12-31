using System.Net.Http.Headers;
using System.Security.Claims;
using TokoProBlaze.Blazor.Features.Akun.Services;

namespace TokoProBlaze.Blazor.Features.Pengaturan.Services;

public static class BackupDownload
{
    /// <summary>Unduhan lewat aplikasi web, karena browser tidak memegang token API.</summary>
    public static void MapBackupDownload(this IEndpointRouteBuilder app) =>
        app.MapGet("/unduh/backup", async (string name, ClaimsPrincipal user, IHttpClientFactory clients, HttpContext context) =>
        {
            var client = clients.CreateClient("api");
            client.Timeout = Timeout.InfiniteTimeSpan;
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/backup/file?name={Uri.EscapeDataString(name)}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", user.FindFirst(UserClaims.ApiToken)?.Value);
            var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
            context.Response.RegisterForDispose(response);
            return response.IsSuccessStatusCode
                ? Results.Stream(await response.Content.ReadAsStreamAsync(context.RequestAborted), "application/octet-stream", name)
                : Results.StatusCode((int)response.StatusCode);
        }).RequireAuthorization();
}
