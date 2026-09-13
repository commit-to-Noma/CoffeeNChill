using CoffeeNChill.Functions.Properties.DTOs;
using CoffeeNChill.Functions.Properties.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CoffeeNChill.Functions.Properties.Functions
{
    public class ListStaffDocumentFunction
    {
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<ListStaffDocumentFunction> _logger;

        public ListStaffDocumentFunction(IFileStorageService fileStorageService, ILogger<ListStaffDocumentFunction> logger)
        {
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        [Function("ListStaffDocuments")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "documents")] HttpRequest req)
        {
            var documents = await _fileStorageService.GetaLLDocumentsAsync();

            var response = documents.Select(d => new StaffDocumentResponse
            {
                FileName = d.FileName,
                DirectoryName = d.DirectoryName,
                Url = d.Url,
                Size = d.Size,
                ContentType = d.ContentType,
                UploadedOn = d.UploadedOn
            }).ToList();

            _logger.LogInformation("Listed {Count} staff documents", response.Count);

            return new OkObjectResult(response);
        }
    }
}
