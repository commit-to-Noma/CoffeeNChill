using System.Net;
using CoffeeNChill.Functions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Functions
{
    public class UploadStaffDocumentFunction
    {
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<UploadStaffDocumentFunction> _logger;

        public UploadStaffDocumentFunction(
            IFileStorageService fileStorageService,
            ILogger<UploadStaffDocumentFunction> logger)
        {
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        [Function("UploadDocument")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(
                AuthorizationLevel.Function,
                "post",
                Route = "documents/{directory}")]
            HttpRequestData req,
            string directory)
        {
            try
            {
                var fileName =
                    req.Headers.GetValues("x-file-name").FirstOrDefault();

                if (string.IsNullOrWhiteSpace(fileName))
                {
                    var badRequest =
                        req.CreateResponse(HttpStatusCode.BadRequest);

                    await badRequest.WriteAsJsonAsync(new
                    {
                        message = "Please provide the x-file-name header."
                    });

                    return badRequest;
                }

                await _fileStorageService.UploadDocumentAsync(
                    req.Body,
                    fileName,
                    directory);

                var response =
                    req.CreateResponse(HttpStatusCode.OK);

                await response.WriteAsJsonAsync(new
                {
                    message = "Document uploaded successfully.",
                    fileName = fileName,
                    directory = directory
                });

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error uploading document.");

                var response =
                    req.CreateResponse(
                        HttpStatusCode.InternalServerError);

                await response.WriteAsJsonAsync(new
                {
                    message = "Error uploading document.",
                    error = ex.Message
                });

                return response;
            }
        }
    }
}