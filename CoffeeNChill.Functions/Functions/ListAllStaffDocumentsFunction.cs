using System.Net;
using CoffeeNChill.Functions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Functions
{
    public class ListAllStaffDocumentsFunction
    {
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<ListAllStaffDocumentsFunction> _logger;

        public ListAllStaffDocumentsFunction(
            IFileStorageService fileStorageService,
            ILogger<ListAllStaffDocumentsFunction> logger)
        {
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        [Function("ListAllStaffDocuments")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(
                AuthorizationLevel.Function,
                "get",
                Route = "documents/{directory}")]
            HttpRequestData req,
            string directory)
        {
            try
            {
                var documents = await _fileStorageService.GetAllDocumentsAsync(directory);

                var response = req.CreateResponse(HttpStatusCode.OK);
                await response.WriteAsJsonAsync(new
                {
                    directory = directory,
                    count = documents.Count,
                    documents = documents
                });

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error listing documents for directory '{Directory}'.", directory);

                var response = req.CreateResponse(HttpStatusCode.InternalServerError);
                await response.WriteAsJsonAsync(new
                {
                    message = "Error listing documents.",
                    error = ex.Message
                });

                return response;
            }
        }
    }
}