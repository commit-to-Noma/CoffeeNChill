using System.Net;
using CoffeeNChill.Functions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Functions
{
    public class DeleteStaffDocumentFunction
    {
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<DeleteStaffDocumentFunction> _logger;

        public DeleteStaffDocumentFunction(
            IFileStorageService fileStorageService,
            ILogger<DeleteStaffDocumentFunction> logger)
        {
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        [Function("DeleteDocument")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(
                AuthorizationLevel.Function,
                "delete",
                Route = "documents/{directory}/{fileName}")]
            HttpRequestData req,
            string directory,
            string fileName)
        {
            try
            {
                await _fileStorageService.DeleteDocumentAsync(fileName, directory);

                var response = req.CreateResponse(HttpStatusCode.OK);
                await response.WriteAsJsonAsync(new
                {
                    message = $"Document '{fileName}' deleted successfully from directory '{directory}'."
                });

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting document '{FileName}' from directory '{Directory}'.", fileName, directory);

                var response = req.CreateResponse(HttpStatusCode.InternalServerError);
                await response.WriteAsJsonAsync(new
                {
                    message = "Error deleting document.",
                    error = ex.Message
                });

                return response;
            }
        }
    }
}