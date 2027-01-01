using System.Text;

namespace TokoProBlaze.Blazor.Features.Pengaturan.Services;

/// <summary>
/// Meneruskan permintaan halaman setup ke API. Kuncinya diperiksa API; header khusus X-Setup-Key
/// tidak bisa dikirim situs lain, jadi tidak perlu token antiforgery.
/// </summary>
public static class SetupProxy
{
    public static void MapSetupProxy(this WebApplication app) =>
        app.MapMethods("/setup/api/{**path}", ["GET", "POST", "DELETE"],
            async (string path, HttpContext http, IHttpClientFactory clients) =>
            {
                using var request = new HttpRequestMessage(new HttpMethod(http.Request.Method),
                    "/api/setup/" + string.Join('/', path.Split('/').Where(p => p is not ("." or "..")).Select(Uri.EscapeDataString)));
                request.Headers.TryAddWithoutValidation("X-Setup-Key", http.Request.Headers["X-Setup-Key"].ToString());
                if (HttpMethods.IsPost(http.Request.Method))
                {
                    using var reader = new StreamReader(http.Request.Body);
                    request.Content = new StringContent(await reader.ReadToEndAsync(), Encoding.UTF8, "application/json");
                }

                using var response = await clients.CreateClient("api").SendAsync(request, http.RequestAborted);
                http.Response.StatusCode = (int)response.StatusCode;
                http.Response.ContentType = response.Content.Headers.ContentType?.ToString();
                if (response.StatusCode != System.Net.HttpStatusCode.NoContent)
                    await response.Content.CopyToAsync(http.Response.Body, http.RequestAborted);
            });
}
