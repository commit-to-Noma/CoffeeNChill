using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoffeeNChill.Gateway.Models;

namespace CoffeeNChill.Gateway.Clients;

public class FunctionsApiClient : IFunctionsApiClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _http;

    public FunctionsApiClient(HttpClient http)
    {
        _http = http;
    }

    // ---------------- Menu ----------------

    public async Task<List<FunctionsMenuItem>> GetMenuAsync(CancellationToken ct)
    {
        using var resp = await _http.GetAsync("menu", ct);
        await EnsureSuccessAsync(resp, ct);
        return await resp.Content.ReadFromJsonAsync<List<FunctionsMenuItem>>(Json, ct) ?? new();
    }

    public async Task<List<FunctionsMenuItem>> GetMenuByCategoryAsync(string category, CancellationToken ct)
    {
        using var resp = await _http.GetAsync($"menu/category/{Esc(category)}", ct);
        await EnsureSuccessAsync(resp, ct);
        return await resp.Content.ReadFromJsonAsync<List<FunctionsMenuItem>>(Json, ct) ?? new();
    }

    public async Task<FunctionsMenuItem?> GetMenuItemAsync(string category, string id, CancellationToken ct)
    {
        using var resp = await _http.GetAsync($"menu/item/{Esc(category)}/{Esc(id)}", ct);
        if (resp.StatusCode == HttpStatusCode.NotFound) return null;
        await EnsureSuccessAsync(resp, ct);
        return await resp.Content.ReadFromJsonAsync<FunctionsMenuItem>(Json, ct);
    }

    public async Task<FunctionsMenuItem> CreateMenuItemAsync(FunctionsCreateMenuItemRequest request, CancellationToken ct)
    {
        using var resp = await _http.PostAsJsonAsync("menu", request, Json, ct);
        await EnsureSuccessAsync(resp, ct);
        return await resp.Content.ReadFromJsonAsync<FunctionsMenuItem>(Json, ct)
               ?? throw new FunctionsApiException(HttpStatusCode.BadGateway, "Functions returned an empty menu item.");
    }

    public async Task<FunctionsMenuItem?> UpdateMenuItemAsync(string category, string id, FunctionsUpdateMenuItemRequest request, CancellationToken ct)
    {
        using var resp = await _http.PutAsJsonAsync($"menu/{Esc(category)}/{Esc(id)}", request, Json, ct);
        if (resp.StatusCode == HttpStatusCode.NotFound) return null;
        await EnsureSuccessAsync(resp, ct);
        return await resp.Content.ReadFromJsonAsync<FunctionsMenuItem>(Json, ct);
    }

    public async Task<bool> DeleteMenuItemAsync(string category, string id, CancellationToken ct)
    {
        using var resp = await _http.DeleteAsync($"menu/{Esc(category)}/{Esc(id)}", ct);
        if (resp.StatusCode == HttpStatusCode.NotFound) return false;
        await EnsureSuccessAsync(resp, ct);
        return true;
    }

    // ---------------- Documents ----------------

    public async Task<List<StaffDocumentDto>> ListDocumentsAsync(CancellationToken ct)
    {
        using var resp = await _http.GetAsync("documents", ct);
        await EnsureSuccessAsync(resp, ct);
        return await resp.Content.ReadFromJsonAsync<List<StaffDocumentDto>>(Json, ct) ?? new();
    }

    public async Task<StaffDocumentDto> UploadDocumentAsync(IFormFile file, string directoryName, CancellationToken ct)
    {
        using var form = new MultipartFormDataContent();
        await using var stream = file.OpenReadStream();

        var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);

        form.Add(fileContent, "file", file.FileName);
        form.Add(new StringContent(directoryName), "directoryName");

        using var resp = await _http.PostAsync("documents/upload", form, ct);
        await EnsureSuccessAsync(resp, ct);
        return await resp.Content.ReadFromJsonAsync<StaffDocumentDto>(Json, ct)
               ?? throw new FunctionsApiException(HttpStatusCode.BadGateway, "Functions returned an empty document.");
    }

    public async Task<HttpResponseMessage?> DownloadDocumentAsync(string fileName, CancellationToken ct)
    {
        var resp = await _http.GetAsync($"documents/{Esc(fileName)}", HttpCompletionOption.ResponseHeadersRead, ct);
        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            resp.Dispose();
            return null;
        }

        try
        {
            await EnsureSuccessAsync(resp, ct);
        }
        catch
        {
            resp.Dispose();
            throw;
        }

        return resp;
    }

    public async Task<bool> DeleteDocumentAsync(string fileName, CancellationToken ct)
    {
        using var resp = await _http.DeleteAsync($"documents/{Esc(fileName)}", ct);
        if (resp.StatusCode == HttpStatusCode.NotFound) return false;
        await EnsureSuccessAsync(resp, ct);
        return true;
    }

    // ---------------- Orders ----------------

    public async Task<FunctionsQueueOrderResult> QueueOrderAsync(FunctionsCreateOrderRequest request, CancellationToken ct)
    {
        using var resp = await _http.PostAsJsonAsync("orders/queue", request, Json, ct);
        await EnsureSuccessAsync(resp, ct);
        return await resp.Content.ReadFromJsonAsync<FunctionsQueueOrderResult>(Json, ct)
               ?? new FunctionsQueueOrderResult { OrderId = request.OrderId, Status = "Queued", Message = "Order queued." };
    }

    // ---------------- Helpers ----------------

    private static string Esc(string value) => Uri.EscapeDataString(value);

    private static async Task EnsureSuccessAsync(HttpResponseMessage resp, CancellationToken ct)
    {
        if (resp.IsSuccessStatusCode) return;

        var body = await resp.Content.ReadAsStringAsync(ct);
        throw new FunctionsApiException(resp.StatusCode, ExtractMessage(body, resp.ReasonPhrase));
    }

    // The Functions return either plain text or {"error": "..."}; normalise both to a message.
    private static string ExtractMessage(string body, string? fallback)
    {
        if (string.IsNullOrWhiteSpace(body)) return fallback ?? "The Functions app returned an error.";

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("error", out var err) &&
                err.ValueKind == JsonValueKind.String)
            {
                return err.GetString() ?? string.Empty;
            }
        }
        catch (JsonException)
        {
            // not JSON, fall through to raw text
        }

        var text = body.Trim();
        return text.Length > 500 ? text[..500] : text;
    }
}
