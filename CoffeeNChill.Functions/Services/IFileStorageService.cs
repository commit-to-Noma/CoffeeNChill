namespace CoffeeNChill.Functions.Services
{
    public interface IFileStorageService
    {
        Task UploadDocumentAsync(
            Stream fileStream,
            string fileName,
            string directoryName);

        Task<Stream?> DownloadDocumentAsync(
            string fileName,
            string directoryName);

        Task DeleteDocumentAsync(
            string fileName,
            string directoryName);

        Task<List<string>> GetAllDocumentsAsync(
            string directoryName);
    }
}