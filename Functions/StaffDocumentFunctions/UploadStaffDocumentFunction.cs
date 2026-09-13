using CoffeeNChill.Functions.Properties.DTOs;
using CoffeeNChill.Functions.Properties.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace CoffeeNChill.Functions.Properties.Functions
{
    public class UploadStaffDocumentFunction
    {
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<UploadStaffDocumentFunction> _logger;

        public UploadStaffDocumentFunction(IFileStorageService fileStorageService, ILogger<UploadStaffDocumentFunction> logger)
        {
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        [Function("UploadStaffDocument")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "documents/upload")] HttpRequest req)
        {
            if (req.Form.Files.Count == 0)
            {
                return new BadRequestObjectResult("No file was uploaded.");
            }

            var file = req.Form.Files[0];
            var directoryName = req.Form["directoryName"].ToString();

            if (string.IsNullOrWhiteSpace(directoryName))
            {
                return new BadRequestObjectResult("directoryName is required.");
            }

            var document = await _fileStorageService.UploadDocumentAsync(file, directoryName);

            var response = new StaffDocumentResponse
            {
                FileName = document.FileName,
                DirectoryName = document.DirectoryName,
                Url = document.Url,
                Size = document.Size,
                ContentType = document.ContentType,
                UploadedOn = document.UploadedOn
            };

            _logger.LogInformation("Uploaded staff document {FileName} to {DirectoryName}", document.FileName, document.DirectoryName);

            return new OkObjectResult(response);
        }
    }
}
