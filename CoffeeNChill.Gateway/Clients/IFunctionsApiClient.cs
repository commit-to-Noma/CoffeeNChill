using CoffeeNChill.Gateway.Models;

namespace CoffeeNChill.Gateway.Clients;

/// <summary>Typed HTTP client for the CoffeeNChill Azure Functions app.</summary>
public interface IFunctionsApiClient
{
    Task<List<FunctionsMenuItem>> GetMenuAsync(CancellationToken ct);
    Task<List<FunctionsMenuItem>> GetMenuByCategoryAsync(string category, CancellationToken ct);
    Task<FunctionsMenuItem?> GetMenuItemAsync(string category, string id, CancellationToken ct);
    Task<FunctionsMenuItem> CreateMenuItemAsync(FunctionsCreateMenuItemRequest request, CancellationToken ct);
    Task<FunctionsMenuItem?> UpdateMenuItemAsync(string category, string id, FunctionsUpdateMenuItemRequest request, CancellationToken ct);
    Task<bool> DeleteMenuItemAsync(string category, string id, CancellationToken ct);

    Task<List<StaffDocumentDto>> ListDocumentsAsync(CancellationToken ct);
    Task<StaffDocumentDto> UploadDocumentAsync(IFormFile file, string directoryName, CancellationToken ct);

    /// <summary>Returns null when the document does not exist. The caller must dispose the response.</summary>
    Task<HttpResponseMessage?> DownloadDocumentAsync(string fileName, CancellationToken ct);
    Task<bool> DeleteDocumentAsync(string fileName, CancellationToken ct);

    Task<FunctionsQueueOrderResult> QueueOrderAsync(FunctionsCreateOrderRequest request, CancellationToken ct);
}
