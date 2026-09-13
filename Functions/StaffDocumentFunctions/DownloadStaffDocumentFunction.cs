using CoffeeNChill.Functions.Properties.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace CoffeeNChill.Functions.Properties.Functions
{
    public class DownloadStaffDocumentFunction
    {
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<DownloadStaffDocumentFunction> _logger;

        public DownloadStaffDocumentFunction(IFileStorageService fileStorageService, ILogger<DownloadStaffDocumentFunction> logger)
        {
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        [Function("DownloadStaffDocument")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "documents/download/{fileName}")] HttpRequest req,
            string fileName)
        {
            var document = await _fileStorageService.DownloadDocumentAsync(fileName);

            if (document == null)
            {
                return new NotFoundObjectResult($"Document '{fileName}' was not found.");
            }

            _logger.LogInformation("Downloaded staff document {FileName}", fileName);

            return new FileStreamResult(document.Stream, document.ContentType)
            {
                FileDownloadName = fileName
            };
        }
    }
}
