using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using CoffeeNChill.Functions.Properties.Interfaces;
using CoffeeNChill.Functions.Properties.Models;
using Microsoft.AspNetCore.Http;

namespace CoffeeNChill.Functions.Properties.Services
{
    // NOTE: Azurite does not emulate Azure File Shares (Blob, Queue, and Table only).
    // This service was switched from ShareClient (Azure Files) to BlobContainerClient
    // (Azure Blob Storage) so staff documents can be developed and tested locally
    // against Azurite. See: https://github.com/Azure/Azurite (Service Support section).
    public class FileStorageService : IFileStorageService
    {
        private readonly BlobContainerClient _containerClient;

        public FileStorageService(string connectionString, string containerName = "staff-docs")
        {
            _containerClient = new BlobContainerClient(connectionString, containerName);
            _containerClient.CreateIfNotExists(PublicAccessType.None);
        }

        public async Task<StaffDocument> UploadDocumentAsync(IFormFile file, string directoryName)
        {
            var blobName = BuildBlobName(directoryName, file.FileName);
            var blobClient = _containerClient.GetBlobClient(blobName);

            var contentType = string.IsNullOrWhiteSpace(file.ContentType)
                ? "application/octet-stream"
                : file.ContentType;

            using (var stream = file.OpenReadStream())
            {
                await blobClient.UploadAsync(stream, new BlobHttpHeaders
                {
                    ContentType = contentType
                });
            }

            return new StaffDocument
            {
                FileName = file.FileName,
                DirectoryName = directoryName,
                Url = blobClient.Uri.ToString(),
                Size = file.Length,
                ContentType = contentType,
                UploadedOn = DateTimeOffset.UtcNow
            };
        }

        public async Task<DownloadedDocument?> DownloadDocumentAsync(string fileName)
        {
            var blobClient = await FindBlobClientAsync(fileName);
            if (blobClient is null)
            {
                return null;
            }

            var download = await blobClient.DownloadStreamingAsync();

            return new DownloadedDocument
            {
                Stream = download.Value.Content,
                ContentType = string.IsNullOrWhiteSpace(download.Value.Details.ContentType)
                    ? "application/octet-stream"
                    : download.Value.Details.ContentType
            };
        }

        public async Task<bool> DeleteDocumentAsync(string fileName)
        {
            var blobClient = await FindBlobClientAsync(fileName);
            if (blobClient is null)
            {
                return false;
            }

            var response = await blobClient.DeleteIfExistsAsync();
            return response.Value;
        }

        public async Task<List<StaffDocument>> GetaLLDocumentsAsync()
        {
            var results = new List<StaffDocument>();

            await foreach (var blobItem in _containerClient.GetBlobsAsync())
            {
                var (directoryName, fileName) = SplitBlobName(blobItem.Name);
                var blobClient = _containerClient.GetBlobClient(blobItem.Name);

                results.Add(new StaffDocument
                {
                    FileName = fileName,
                    DirectoryName = directoryName,
                    Url = blobClient.Uri.ToString(),
                    Size = blobItem.Properties.ContentLength ?? 0,
                    ContentType = blobItem.Properties.ContentType,
                    UploadedOn = blobItem.Properties.LastModified ?? DateTimeOffset.UtcNow
                });
            }

            return results;
        }

        // ---- Helpers ----

        private static string BuildBlobName(string directoryName, string fileName)
        {
            return string.IsNullOrWhiteSpace(directoryName)
                ? fileName
                : $"{directoryName.Trim('/')}/{fileName}";
        }

        private static (string DirectoryName, string FileName) SplitBlobName(string blobName)
        {
            var lastSlash = blobName.LastIndexOf('/');
            if (lastSlash < 0)
            {
                return (string.Empty, blobName);
            }

            return (blobName[..lastSlash], blobName[(lastSlash + 1)..]);
        }

        // Searches by file name only, matching the previous ShareClient behaviour
        // of finding a file anywhere in the share regardless of subdirectory.
        private async Task<BlobClient?> FindBlobClientAsync(string fileName)
        {
            await foreach (var blobItem in _containerClient.GetBlobsAsync())
            {
                var (_, name) = SplitBlobName(blobItem.Name);
                if (name == fileName)
                {
                    return _containerClient.GetBlobClient(blobItem.Name);
                }
            }

            return null;
        }
    }
}