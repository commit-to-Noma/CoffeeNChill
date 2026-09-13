using CoffeeNChill.Functions.Properties.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace CoffeeNChill.Functions.Properties.Functions
{
    public class DeleteStaffDocumentFunction
    {
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<DeleteStaffDocumentFunction> _logger;

        public DeleteStaffDocumentFunction(IFileStorageService fileStorageService, ILogger<DeleteStaffDocumentFunction> logger)
        {
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        [Function("DeleteStaffDocument")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "documents/{fileName}")] HttpRequest req,
            string fileName)
        {
            var deleted = await _fileStorageService.DeleteDocumentAsync(fileName);

            if (!deleted)
            {
                return new NotFoundObjectResult($"Document '{fileName}' was not found.");
            }

            _logger.LogInformation("Deleted staff document {FileName}", fileName);

            return new NoContentResult();
        }
    }
}
