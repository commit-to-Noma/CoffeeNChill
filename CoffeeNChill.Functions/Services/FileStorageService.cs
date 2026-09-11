using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;

namespace CoffeeNChill.Functions.Services
{
    public class FileStorageService : IFileStorageService
    {
        private readonly BlobContainerClient _containerClient;

        public FileStorageService(IConfiguration configuration)
        {
            string connectionString = configuration["AzureWebJobsStorage"]
                ?? "UseDevelopmentStorage=true";

            var blobServiceClient = new BlobServiceClient(connectionString);
            _containerClient = blobServiceClient.GetBlobContainerClient("staffdocuments");
        }

        private async Task EnsureContainerExistsAsync()
        {
            await _containerClient.CreateIfNotExistsAsync();
        }

        public async Task UploadDocumentAsync(
            Stream fileStream,
            string fileName,
            string directoryName)
        {
            await EnsureContainerExistsAsync();

            string blobPath = string.IsNullOrWhiteSpace(directoryName)
                ? fileName
                : $"{directoryName}/{fileName}";

            var blobClient = _containerClient.GetBlobClient(blobPath);
            await blobClient.UploadAsync(fileStream, overwrite: true);
        }

        public async Task<Stream?> DownloadDocumentAsync(
            string fileName,
            string directoryName)
        {
            await EnsureContainerExistsAsync();

            string blobPath = string.IsNullOrWhiteSpace(directoryName)
                ? fileName
                : $"{directoryName}/{fileName}";

            var blobClient = _containerClient.GetBlobClient(blobPath);

            if (!await blobClient.ExistsAsync())
            {
                return null;
            }

            var downloadInfo = await blobClient.DownloadStreamingAsync();
            return downloadInfo.Value.Content;
        }

        public async Task DeleteDocumentAsync(
            string fileName,
            string directoryName)
        {
            await EnsureContainerExistsAsync();

            string blobPath = string.IsNullOrWhiteSpace(directoryName)
                ? fileName
                : $"{directoryName}/{fileName}";

            var blobClient = _containerClient.GetBlobClient(blobPath);
            await blobClient.DeleteIfExistsAsync();
        }

        public async Task<List<string>> GetAllDocumentsAsync(string directoryName)
        {
            await EnsureContainerExistsAsync();

            var documents = new List<string>();
            string prefix = string.IsNullOrWhiteSpace(directoryName) ? string.Empty : $"{directoryName}/";

            // Pass 'default' as the 5th argument for CancellationToken
            await foreach (var item in _containerClient.GetBlobsByHierarchyAsync(
                BlobTraits.None,
                BlobStates.None,
                "/",
                prefix,
                default))
            {
                if (item.IsBlob)
                {
                    string fileName = item.Blob.Name.Substring(prefix.Length);
                    documents.Add(fileName);
                }
            }

            return documents;
        }
    }
}